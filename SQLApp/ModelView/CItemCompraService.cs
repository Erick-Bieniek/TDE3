using SQLApp.Model;
using SQLite;

namespace SQLApp.ModelView
{
    public class CItemCompraService
    {
        private const int QuantidadeMaxima = 10_000;

        // ===================== VALIDAÇÕES (back-end) =====================
        private static void ValidarCampos(CItemCompra item)
        {
            if (item == null)
                throw new ValidacaoException("Item inválido.");
            if (item.CodigoCompra <= 0)
                throw new ValidacaoException("Selecione (ou crie) uma compra antes de adicionar itens.");
            if (item.CodigoProduto <= 0)
                throw new ValidacaoException("Selecione o produto.");
            if (item.Quantidade <= 0)
                throw new ValidacaoException("A quantidade deve ser maior que zero.");
            if (item.Quantidade > QuantidadeMaxima)
                throw new ValidacaoException($"A quantidade máxima por item é {QuantidadeMaxima}.");
        }

        // Validações que dependem do banco (executadas dentro da transação)
        private static CProduto ValidarNoBanco(SQLiteConnection conn, CItemCompra item)
        {
            if (conn.Find<CCompra>(item.CodigoCompra) == null)
                throw new ValidacaoException("A compra informada não existe.");

            var produto = conn.Find<CProduto>(item.CodigoProduto);
            if (produto == null)
                throw new ValidacaoException("O produto informado não existe.");

            int repetido = conn.ExecuteScalar<int>(
                @"SELECT COUNT(*) FROM ItemCompra
                   WHERE CodigoCompra = ? AND CodigoProduto = ? AND CodigoItem <> ?",
                item.CodigoCompra, item.CodigoProduto, item.CodigoItem);
            if (repetido > 0)
                throw new ValidacaoException(
                    "Este produto já está na compra. Selecione o item na lista e altere a quantidade.");

            if (produto.QtdEstoque < item.Quantidade)
                throw new ValidacaoException(
                    $"Estoque insuficiente para \"{produto.NomeProduto}\". Disponível: {produto.QtdEstoque}.");

            return produto;
        }

        // ===================== CRUD =====================
        public async Task Inserir(CItemCompra item)
        {
            ValidarCampos(item);
            item.CodigoItem = 0;

            var db = await Database.GetConnectionAsync();
            await db.RunInTransactionAsync(conn =>
            {
                var produto = ValidarNoBanco(conn, item);

                item.ValorParcial = Math.Round(produto.Preco * item.Quantidade, 2);

                // Baixa no estoque
                produto.QtdEstoque -= item.Quantidade;
                conn.Update(produto);

                conn.Insert(item);
                CCompraService.RecalcularTotal(conn, item.CodigoCompra);
            });
        }

        public async Task Alterar(CItemCompra item)
        {
            ValidarCampos(item);

            var db = await Database.GetConnectionAsync();
            await db.RunInTransactionAsync(conn =>
            {
                var antigo = conn.Find<CItemCompra>(item.CodigoItem);
                if (antigo == null)
                    throw new ValidacaoException("Item não encontrado para alteração.");
                if (antigo.CodigoCompra != item.CodigoCompra)
                    throw new ValidacaoException("Este item pertence a outra compra.");

                // Devolve ao estoque a quantidade antiga
                var produtoAntigo = conn.Find<CProduto>(antigo.CodigoProduto);
                if (produtoAntigo != null)
                {
                    produtoAntigo.QtdEstoque += antigo.Quantidade;
                    conn.Update(produtoAntigo);
                }

                // Valida e aplica a nova quantidade/produto
                // (se der erro, a transação desfaz a devolução acima)
                var produto = ValidarNoBanco(conn, item);

                item.ValorParcial = Math.Round(produto.Preco * item.Quantidade, 2);
                produto.QtdEstoque -= item.Quantidade;
                conn.Update(produto);

                conn.Update(item);
                CCompraService.RecalcularTotal(conn, item.CodigoCompra);
            });
        }

        public async Task Excluir(int codigoItem)
        {
            var db = await Database.GetConnectionAsync();
            await db.RunInTransactionAsync(conn =>
            {
                var item = conn.Find<CItemCompra>(codigoItem);
                if (item == null)
                    throw new ValidacaoException("Item não encontrado para exclusão.");

                // Devolve ao estoque
                var produto = conn.Find<CProduto>(item.CodigoProduto);
                if (produto != null)
                {
                    produto.QtdEstoque += item.Quantidade;
                    conn.Update(produto);
                }

                conn.Delete<CItemCompra>(codigoItem);
                CCompraService.RecalcularTotal(conn, item.CodigoCompra);
            });
        }

        public async Task<List<CItemCompraView>> ListarPorCompra(int codigoCompra)
        {
            var db = await Database.GetConnectionAsync();
            return await db.QueryAsync<CItemCompraView>(@"
                SELECT i.CodigoItem, i.CodigoProduto, i.CodigoCompra,
                       p.NomeProduto, p.Preco, i.Quantidade, i.ValorParcial
                  FROM ItemCompra i
                  JOIN Produto p ON p.CodigoProduto = i.CodigoProduto
                 WHERE i.CodigoCompra = ?
                 ORDER BY i.CodigoItem", codigoCompra);
        }
    }
}
