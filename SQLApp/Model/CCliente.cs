using SQLite;

namespace SQLApp.Model
{
    // Tabela Cliente
    [Table("Cliente")]
    public class CCliente
    {
        [PrimaryKey, AutoIncrement]
        public int CodigoCliente { get; set; }

        [MaxLength(50), NotNull]
        public string Nome { get; set; } = string.Empty;

        // INT(10) -> até 10 dígitos, por isso long (int vai só até 2.147.483.647)
        [NotNull, Unique]
        public long RG { get; set; }

        [MaxLength(14), NotNull]
        public string Telefone { get; set; } = string.Empty;

        // Texto exibido nos Pickers (não é coluna do banco)
        [Ignore]
        public string Descricao => $"{CodigoCliente} - {Nome}";
    }
}
