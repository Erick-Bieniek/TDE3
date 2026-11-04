# SQLApp – TDE Banco de Dados Relacional com .NET MAUI

Aplicativo .NET MAUI (.NET 10) com banco de dados relacional SQLite, baseado no SQLApp desenvolvido em aula.

**Aluno:** Erick Bieniek – Ciência da Computação – URI Erechim

## Modelo lógico

| Tabela | Campos |
|---|---|
| **Cliente** | CodigoCliente (PK), Nome, RG, Telefone |
| **Produto** | CodigoProduto (PK), NomeProduto, Tipo, Preco, QtdEstoque |
| **Compra** | CodigoCompra (PK), DataCompra, ValorTotal, CodigoCliente (FK → Cliente) |
| **ItemCompra** | CodigoItem (PK), CodigoProduto (FK → Produto), CodigoCompra (FK → Compra), Quantidade, ValorParcial |

Relacionamentos: Cliente (1,1) → (1,n) Compra · Compra (1,1) → (1,n) ItemCompra · Produto (1,1) → (1,n) ItemCompra.

As tabelas são criadas com `FOREIGN KEY` reais (`PRAGMA foreign_keys = ON`).

## Funcionalidades

- **Menu principal** (página inicial + menu lateral) com acesso a Clientes, Produtos e Compras.
- **CRUD completo** nas 4 tabelas (o CRUD de ItemCompra fica dentro da página de Compras).
- **Validações no back-end** (classes `Service` em `ModelView/`) antes de acessar o banco:
  - Cliente: nome obrigatório (3–50, sem números), RG numérico de até 10 dígitos e único, telefone com 10–11 dígitos (máx. 14 caracteres).
  - Produto: nome e tipo obrigatórios (máx. 50), preço > 0, estoque ≥ 0.
  - Compra: cliente existente, data não futura.
  - ItemCompra: compra e produto existentes, quantidade > 0, estoque suficiente, produto não repetido na mesma compra.
  - Integridade: não exclui cliente com compras nem produto usado em compras.
- **Regras de negócio**: `ValorParcial = Quantidade × Preço`, `ValorTotal = soma dos itens`, baixa/devolução automática de estoque (com transação).

## Estrutura

```
SQLApp/
├── Model/        CCliente, CProduto, CCompra, CItemCompra
├── ModelView/    Database (conexão + DDL), Services com validações
└── View/         MenuPage, ClientePage, ProdutoPage, CompraPage
```

## Pacotes NuGet

- `sqlite-net-pcl`
- `SQLiteNetExtensions.Async`

## Como executar

Abrir `SQLApp.slnx` no Visual Studio 2026 (workload .NET MAUI), selecionar **Windows Machine** ou um emulador Android e executar (F5).
