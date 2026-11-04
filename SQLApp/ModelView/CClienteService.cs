using SQLApp.Model;

namespace SQLApp.ModelView
{
    public class CClienteService
    {
        // ===================== VALIDAÇÕES (back-end) =====================
        private static void Validar(CCliente c)
        {
            if (c == null)
                throw new ValidacaoException("Cliente inválido.");

            c.Nome = (c.Nome ?? string.Empty).Trim();
            c.Telefone = (c.Telefone ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(c.Nome))
                throw new ValidacaoException("O nome do cliente é obrigatório.");
            if (c.Nome.Length < 3)
                throw new ValidacaoException("O nome deve ter pelo menos 3 caracteres.");
            if (c.Nome.Length > 50)
                throw new ValidacaoException("O nome deve ter no máximo 50 caracteres.");
            if (c.Nome.Any(char.IsDigit))
                throw new ValidacaoException("O nome não pode conter números.");

            // RG: INT(10) -> de 1 a 10 dígitos
            if (c.RG <= 0 || c.RG > 9_999_999_999)
                throw new ValidacaoException("O RG deve ser um número de 1 a 10 dígitos.");

            if (string.IsNullOrWhiteSpace(c.Telefone))
                throw new ValidacaoException("O telefone é obrigatório.");
            if (c.Telefone.Length > 14)
                throw new ValidacaoException("O telefone deve ter no máximo 14 caracteres. Ex.: (54)99999-9999");
            if (c.Telefone.Any(ch => !char.IsDigit(ch) && "()- ".IndexOf(ch) < 0))
                throw new ValidacaoException("O telefone só pode conter números, parênteses, hífen e espaço.");
            int digitos = c.Telefone.Count(char.IsDigit);
            if (digitos < 10 || digitos > 11)
                throw new ValidacaoException("O telefone deve ter 10 ou 11 dígitos (com DDD).");
        }

        private static async Task ValidarRGUnico(CCliente c)
        {
            var db = await Database.GetConnectionAsync();
            int qtd = await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Cliente WHERE RG = ? AND CodigoCliente <> ?",
                c.RG, c.CodigoCliente);
            if (qtd > 0)
                throw new ValidacaoException("Já existe um cliente cadastrado com esse RG.");
        }

        // ===================== CRUD =====================
        public async Task<int> Inserir(CCliente c)
        {
            Validar(c);
            c.CodigoCliente = 0;
            await ValidarRGUnico(c);

            var db = await Database.GetConnectionAsync();
            return await db.InsertAsync(c);
        }

        public async Task<int> Alterar(CCliente c)
        {
            Validar(c);
            if (await ObterPorCodigo(c.CodigoCliente) == null)
                throw new ValidacaoException("Cliente não encontrado para alteração.");
            await ValidarRGUnico(c);

            var db = await Database.GetConnectionAsync();
            return await db.UpdateAsync(c);
        }

        public async Task<int> Excluir(int codigo)
        {
            var db = await Database.GetConnectionAsync();

            if (await ObterPorCodigo(codigo) == null)
                throw new ValidacaoException("Cliente não encontrado para exclusão.");

            // Integridade referencial: não exclui cliente com compras
            int compras = await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Compra WHERE CodigoCliente = ?", codigo);
            if (compras > 0)
                throw new ValidacaoException(
                    $"Este cliente possui {compras} compra(s) cadastrada(s). Exclua as compras antes.");

            return await db.DeleteAsync<CCliente>(codigo);
        }

        public async Task<CCliente?> ObterPorCodigo(int codigo)
        {
            var db = await Database.GetConnectionAsync();
            return await db.FindAsync<CCliente>(codigo);
        }

        public async Task<List<CCliente>> Listar()
        {
            var db = await Database.GetConnectionAsync();
            return await db.Table<CCliente>().OrderBy(c => c.Nome).ToListAsync();
        }

        // Busca por nome (SearchBar) - consulta parametrizada
        public async Task<List<CCliente>> BuscarPorNome(string? nome)
        {
            var db = await Database.GetConnectionAsync();
            return await db.QueryAsync<CCliente>(
                "SELECT * FROM Cliente WHERE Nome LIKE ? ORDER BY Nome",
                $"%{nome ?? string.Empty}%");
        }
    }
}
