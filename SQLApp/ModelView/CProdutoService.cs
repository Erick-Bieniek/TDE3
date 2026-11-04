using SQLApp.Model;

namespace SQLApp.ModelView
{
    public class CProdutoService
    {
        // ===================== VALIDAÇÕES (back-end) =====================
        private static void Validar(CProduto p)
        {
            if (p == null)
                throw new ValidacaoException("Produto inválido.");

            p.NomeProduto = (p.NomeProduto ?? string.Empty).Trim();
            p.Tipo = (p.Tipo ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(p.NomeProduto))
                throw new ValidacaoException("O nome do produto é obrigatório.");
            if (p.NomeProduto.Length > 50)
                throw new ValidacaoException("O nome do produto deve ter no máximo 50 caracteres.");

            if (string.IsNullOrWhiteSpace(p.Tipo))
                throw new ValidacaoException("O tipo do produto é obrigatório.");
            if (p.Tipo.Length > 50)
                throw new ValidacaoException("O tipo deve ter no máximo 50 caracteres.");

            if (p.Preco <= 0)
                throw new ValidacaoException("O preço deve ser maior que zero.");
            if (p.Preco > 1_000_000)
                throw new ValidacaoException("O preço informado é muito alto.");
            p.Preco = Math.Round(p.Preco, 2);

            if (p.QtdEstoque < 0)
                throw new ValidacaoException("A quantidade em estoque não pode ser negativa.");
        }

        // ===================== CRUD =====================
        public async Task<int> Inserir(CProduto p)
        {
            Validar(p);
            p.CodigoProduto = 0;
            var db = await Database.GetConnectionAsync();
            return await db.InsertAsync(p);
        }

        public async Task<int> Alterar(CProduto p)
        {
            Validar(p);
            if (await ObterPorCodigo(p.CodigoProduto) == null)
                throw new ValidacaoException("Produto não encontrado para alteração.");

            var db = await Database.GetConnectionAsync();
            return await db.UpdateAsync(p);
        }

        public async Task<int> Excluir(int codigo)
        {
            var db = await Database.GetConnectionAsync();

            if (await ObterPorCodigo(codigo) == null)
                throw new ValidacaoException("Produto não encontrado para exclusão.");

            // Integridade referencial: não exclui produto usado em compras
            int itens = await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM ItemCompra WHERE CodigoProduto = ?", codigo);
            if (itens > 0)
                throw new ValidacaoException(
                    $"Este produto está em {itens} item(ns) de compra. Remova-o das compras antes.");

            return await db.DeleteAsync<CProduto>(codigo);
        }

        public async Task<CProduto?> ObterPorCodigo(int codigo)
        {
            var db = await Database.GetConnectionAsync();
            return await db.FindAsync<CProduto>(codigo);
        }

        public async Task<List<CProduto>> Listar()
        {
            var db = await Database.GetConnectionAsync();
            return await db.Table<CProduto>().OrderBy(p => p.NomeProduto).ToListAsync();
        }

        public async Task<List<CProduto>> BuscarPorNome(string? nome)
        {
            var db = await Database.GetConnectionAsync();
            return await db.QueryAsync<CProduto>(
                "SELECT * FROM Produto WHERE NomeProduto LIKE ? OR Tipo LIKE ? ORDER BY NomeProduto",
                $"%{nome ?? string.Empty}%", $"%{nome ?? string.Empty}%");
        }
    }
}
