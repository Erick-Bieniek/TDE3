using SQLApp.Model;
using SQLite;

namespace SQLApp.ModelView
{
    public class CCompraService
    {
        private const string SqlListagem = @"
            SELECT c.CodigoCompra, c.DataCompra, c.ValorTotal, c.CodigoCliente,
                   cl.Nome AS NomeCliente
              FROM Compra c
              JOIN Cliente cl ON cl.CodigoCliente = c.CodigoCliente";

        // ===================== VALIDAÇÕES (back-end) =====================
        private static async Task Validar(CCompra c)
        {
            if (c == null)
                throw new ValidacaoException("Compra inválida.");

            if (c.CodigoCliente <= 0)
                throw new ValidacaoException("Selecione o cliente da compra.");

            var db = await Database.GetConnectionAsync();
            if (await db.FindAsync<CCliente>(c.CodigoCliente) == null)
                throw new ValidacaoException("O cliente informado não existe.");

            c.DataCompra = c.DataCompra.Date;
            if (c.DataCompra > DateTime.Today)
                throw new ValidacaoException("A data da compra não pode ser no futuro.");
            if (c.DataCompra < new DateTime(2000, 1, 1))
                throw new ValidacaoException("Data da compra inválida.");
        }

        // Recalcula o ValorTotal da compra com base na soma dos itens
        internal static void RecalcularTotal(SQLiteConnection conn, int codigoCompra)
        {
            conn.Execute(@"
                UPDATE Compra
                   SET ValorTotal = (SELECT ROUND(COALESCE(SUM(ValorParcial), 0), 2)
                                       FROM ItemCompra WHERE CodigoCompra = ?)
                 WHERE CodigoCompra = ?", codigoCompra, codigoCompra);
        }

        // ===================== CRUD =====================
        // Retorna o código da compra criada
        public async Task<int> Inserir(CCompra c)
        {
            await Validar(c);
            c.CodigoCompra = 0;
            c.ValorTotal = 0; // o total é calculado a partir dos itens

            var db = await Database.GetConnectionAsync();
            await db.InsertAsync(c);
            return c.CodigoCompra;
        }

        public async Task<int> Alterar(CCompra c)
        {
            await Validar(c);

            var db = await Database.GetConnectionAsync();
            var existente = await db.FindAsync<CCompra>(c.CodigoCompra);
            if (existente == null)
                throw new ValidacaoException("Compra não encontrada para alteração.");

            // Só cliente e data são alteráveis; o total vem dos itens
            existente.CodigoCliente = c.CodigoCliente;
            existente.DataCompra = c.DataCompra;
            return await db.UpdateAsync(existente);
        }

        // Exclui a compra, seus itens e devolve os produtos ao estoque
        public async Task Excluir(int codigoCompra)
        {
            var db = await Database.GetConnectionAsync();

            await db.RunInTransactionAsync(conn =>
            {
                var compra = conn.Find<CCompra>(codigoCompra);
                if (compra == null)
                    throw new ValidacaoException("Compra não encontrada para exclusão.");

                var itens = conn.Query<CItemCompra>(
                    "SELECT * FROM ItemCompra WHERE CodigoCompra = ?", codigoCompra);

                foreach (var item in itens)
                {
                    var produto = conn.Find<CProduto>(item.CodigoProduto);
                    if (produto != null)
                    {
                        produto.QtdEstoque += item.Quantidade;
                        conn.Update(produto);
                    }
                }

                conn.Execute("DELETE FROM ItemCompra WHERE CodigoCompra = ?", codigoCompra);
                conn.Delete<CCompra>(codigoCompra);
            });
        }

        public async Task<CCompra?> ObterPorCodigo(int codigo)
        {
            var db = await Database.GetConnectionAsync();
            return await db.FindAsync<CCompra>(codigo);
        }

        public async Task<List<CCompraView>> Listar()
        {
            var db = await Database.GetConnectionAsync();
            return await db.QueryAsync<CCompraView>(
                SqlListagem + " ORDER BY c.CodigoCompra DESC");
        }

        // Busca por nome do cliente (SearchBar)
        public async Task<List<CCompraView>> BuscarPorCliente(string? nome)
        {
            var db = await Database.GetConnectionAsync();
            return await db.QueryAsync<CCompraView>(
                SqlListagem + " WHERE cl.Nome LIKE ? ORDER BY c.CodigoCompra DESC",
                $"%{nome ?? string.Empty}%");
        }
    }
}
