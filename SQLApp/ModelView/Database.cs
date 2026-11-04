using SQLite;

namespace SQLApp.ModelView
{
    // Exceção usada pelas validações de back-end.
    // As páginas capturam e mostram a mensagem ao usuário.
    public class ValidacaoException : Exception
    {
        public ValidacaoException(string mensagem) : base(mensagem) { }
    }

    // Conexão única (compartilhada) com o banco SQLite
    public static class Database
    {
        private const string DatabaseFilename = "loja.db3";

        private const SQLiteOpenFlags Flags =
            SQLiteOpenFlags.ReadWrite |   // leitura e escrita
            SQLiteOpenFlags.Create |      // cria o arquivo se não existir
            SQLiteOpenFlags.SharedCache;  // acesso compartilhado

        private static SQLiteAsyncConnection? _db;
        private static readonly SemaphoreSlim _lock = new(1, 1);

        public static string DatabasePath =>
            Path.Combine(FileSystem.AppDataDirectory, DatabaseFilename);

        public static async Task<SQLiteAsyncConnection> GetConnectionAsync()
        {
            if (_db != null)
                return _db;

            await _lock.WaitAsync();
            try
            {
                if (_db == null)
                {
                    var db = new SQLiteAsyncConnection(DatabasePath, Flags);

                    // Liga a verificação de chaves estrangeiras no SQLite
                    await db.ExecuteAsync("PRAGMA foreign_keys = ON");

                    // Criação das tabelas com as chaves estrangeiras (modelo relacional).
                    // Os tipos seguem o mapeamento do sqlite-net
                    // (decimal -> FLOAT, DateTime -> BIGINT em ticks).
                    await db.ExecuteAsync(@"
                        CREATE TABLE IF NOT EXISTS Cliente (
                            CodigoCliente INTEGER PRIMARY KEY AUTOINCREMENT NOT NULL,
                            Nome          VARCHAR(50) NOT NULL,
                            RG            BIGINT      NOT NULL UNIQUE,
                            Telefone      VARCHAR(14) NOT NULL
                        )");

                    await db.ExecuteAsync(@"
                        CREATE TABLE IF NOT EXISTS Produto (
                            CodigoProduto INTEGER PRIMARY KEY AUTOINCREMENT NOT NULL,
                            NomeProduto   VARCHAR(50) NOT NULL,
                            Tipo          VARCHAR(50) NOT NULL,
                            Preco         FLOAT       NOT NULL CHECK (Preco > 0),
                            QtdEstoque    INTEGER     NOT NULL CHECK (QtdEstoque >= 0)
                        )");

                    await db.ExecuteAsync(@"
                        CREATE TABLE IF NOT EXISTS Compra (
                            CodigoCompra  INTEGER PRIMARY KEY AUTOINCREMENT NOT NULL,
                            DataCompra    BIGINT  NOT NULL,
                            ValorTotal    FLOAT   NOT NULL DEFAULT 0,
                            CodigoCliente INTEGER NOT NULL
                                REFERENCES Cliente (CodigoCliente) ON DELETE RESTRICT
                        )");

                    await db.ExecuteAsync(@"
                        CREATE TABLE IF NOT EXISTS ItemCompra (
                            CodigoItem    INTEGER PRIMARY KEY AUTOINCREMENT NOT NULL,
                            CodigoProduto INTEGER NOT NULL
                                REFERENCES Produto (CodigoProduto) ON DELETE RESTRICT,
                            CodigoCompra  INTEGER NOT NULL
                                REFERENCES Compra (CodigoCompra) ON DELETE CASCADE,
                            Quantidade    INTEGER NOT NULL CHECK (Quantidade > 0),
                            ValorParcial  FLOAT   NOT NULL
                        )");

                    _db = db;
                }
            }
            finally
            {
                _lock.Release();
            }

            return _db;
        }
    }
}
