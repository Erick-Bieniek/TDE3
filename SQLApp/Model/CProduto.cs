using SQLite;

namespace SQLApp.Model
{
    // Tabela Produto
    [Table("Produto")]
    public class CProduto
    {
        [PrimaryKey, AutoIncrement]
        public int CodigoProduto { get; set; }

        [MaxLength(50), NotNull]
        public string NomeProduto { get; set; } = string.Empty;

        [MaxLength(50), NotNull]
        public string Tipo { get; set; } = string.Empty;

        // MONEY
        [NotNull]
        public decimal Preco { get; set; }

        [NotNull]
        public int QtdEstoque { get; set; }

        // Texto exibido nos Pickers (não é coluna do banco)
        [Ignore]
        public string Descricao => $"{CodigoProduto} - {NomeProduto} ({Preco:C}) | Estoque: {QtdEstoque}";
    }
}
