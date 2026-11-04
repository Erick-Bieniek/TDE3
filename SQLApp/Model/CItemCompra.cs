using SQLite;
using SQLiteNetExtensions.Attributes;

namespace SQLApp.Model
{
    // Tabela ItemCompra
    // Obs.: o sqlite-net não suporta chave primária composta, então
    // CodigoItem é a PK e CodigoProduto/CodigoCompra são FKs.
    [Table("ItemCompra")]
    public class CItemCompra
    {
        [PrimaryKey, AutoIncrement]
        public int CodigoItem { get; set; }

        // FK -> Produto (1,1) : ItemCompra (1,n)
        [ForeignKey(typeof(CProduto)), NotNull]
        public int CodigoProduto { get; set; }

        // FK -> Compra (1,1) : ItemCompra (1,n)
        [ForeignKey(typeof(CCompra)), NotNull]
        public int CodigoCompra { get; set; }

        [NotNull]
        public int Quantidade { get; set; }

        // MONEY - Quantidade x Preço do produto
        [NotNull]
        public decimal ValorParcial { get; set; }
    }

    // Classe auxiliar (NÃO é tabela) para listar itens com o nome do produto
    public class CItemCompraView
    {
        public int CodigoItem { get; set; }
        public int CodigoProduto { get; set; }
        public int CodigoCompra { get; set; }
        public string NomeProduto { get; set; } = string.Empty;
        public decimal Preco { get; set; }
        public int Quantidade { get; set; }
        public decimal ValorParcial { get; set; }
    }
}
