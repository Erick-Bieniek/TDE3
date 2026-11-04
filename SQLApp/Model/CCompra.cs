using SQLite;
using SQLiteNetExtensions.Attributes;

namespace SQLApp.Model
{
    // Tabela Compra
    [Table("Compra")]
    public class CCompra
    {
        [PrimaryKey, AutoIncrement]
        public int CodigoCompra { get; set; }

        [NotNull]
        public DateTime DataCompra { get; set; } = DateTime.Today;

        // MONEY - calculado automaticamente pela soma dos itens
        [NotNull]
        public decimal ValorTotal { get; set; }

        // FK -> Cliente (1,1) : Compra (1,n)
        [ForeignKey(typeof(CCliente)), NotNull]
        public int CodigoCliente { get; set; }
    }

    // Classe auxiliar (NÃO é tabela) usada para listar compras
    // com o nome do cliente (resultado de um JOIN)
    public class CCompraView
    {
        public int CodigoCompra { get; set; }
        public DateTime DataCompra { get; set; }
        public decimal ValorTotal { get; set; }
        public int CodigoCliente { get; set; }
        public string NomeCliente { get; set; } = string.Empty;
    }
}
