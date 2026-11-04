using SQLApp.Model;
using SQLApp.ModelView;
using System.Collections.ObjectModel;

namespace SQLApp.View;

public partial class CompraPage : ContentPage
{
    private readonly CCompraService _compraService = new();
    private readonly CItemCompraService _itemService = new();
    private readonly CClienteService _clienteService = new();
    private readonly CProdutoService _produtoService = new();

    private readonly ObservableCollection<CCompraView> _compras = new();
    private readonly ObservableCollection<CItemCompraView> _itens = new();

    private List<CCliente> _clientes = new();
    private List<CProduto> _produtos = new();

    // Compra que está carregada no formulário (0 = nenhuma)
    private int _compraAtual = 0;

    public CompraPage()
    {
        InitializeComponent();

        cvCompras.ItemsSource = _compras;
        cvItens.ItemsSource = _itens;

        pkCliente.ItemDisplayBinding = new Binding(nameof(CCliente.Descricao));
        pkProduto.ItemDisplayBinding = new Binding(nameof(CProduto.Descricao));

        dpData.MaximumDate = DateTime.Today;
        dpData.Date = DateTime.Today;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // Clientes/produtos podem ter mudado nas outras páginas
        await CarregarClientes();
        await CarregarProdutos();
        await CarregarCompras();
        if (_compraAtual > 0)
            await Executar(() => CarregarCompra(_compraAtual));
    }

    // ===================== CARREGAMENTOS =====================
    private async Task CarregarClientes()
    {
        try
        {
            int selecionado = (pkCliente.SelectedItem as CCliente)?.CodigoCliente ?? 0;
            _clientes = await _clienteService.Listar();
            pkCliente.ItemsSource = _clientes;
            pkCliente.SelectedItem = _clientes.FirstOrDefault(c => c.CodigoCliente == selecionado);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro", ex.Message, "OK");
        }
    }

    private async Task CarregarProdutos()
    {
        try
        {
            _produtos = await _produtoService.Listar();
            pkProduto.ItemsSource = _produtos;
            pkProduto.SelectedItem = null;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro", ex.Message, "OK");
        }
    }

    private async Task CarregarCompras()
    {
        try
        {
            var dados = string.IsNullOrWhiteSpace(sbBusca.Text)
                ? await _compraService.Listar()
                : await _compraService.BuscarPorCliente(sbBusca.Text);

            _compras.Clear();
            dados.ForEach(_compras.Add);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro", ex.Message, "OK");
        }
    }

    private async Task CarregarItens()
    {
        _itens.Clear();
        if (_compraAtual <= 0) return;

        var dados = await _itemService.ListarPorCompra(_compraAtual);
        dados.ForEach(_itens.Add);
    }

    // Carrega uma compra no formulário (cabeçalho + itens)
    private async Task CarregarCompra(int codigo)
    {
        var compra = await _compraService.ObterPorCodigo(codigo);
        if (compra == null)
        {
            await DisplayAlertAsync("Aviso", "Compra não encontrada.", "OK");
            LimparCompra();
            return;
        }

        _compraAtual = compra.CodigoCompra;
        txCodigoCompra.Text = compra.CodigoCompra.ToString();
        pkCliente.SelectedItem = _clientes.FirstOrDefault(c => c.CodigoCliente == compra.CodigoCliente);
        dpData.Date = compra.DataCompra;
        lbTotal.Text = compra.ValorTotal.ToString("C");
        lbCompraSelecionada.Text = $"Compra nº {compra.CodigoCompra} selecionada.";
        lbCompraSelecionada.TextColor = Colors.Green;

        await CarregarItens();
    }

    // Recarrega tudo depois de mexer nos itens (estoque e total mudam)
    private async Task AtualizarAposItem()
    {
        LimparItem();
        await CarregarProdutos();
        await CarregarCompra(_compraAtual);
        await CarregarCompras();
    }

    // ===================== FORMULÁRIOS =====================
    private DateTime LerData()
    {
        // Funciona tanto com DateTime quanto com DateTime? (MAUI 10)
        object? valor = dpData.Date;
        return valor is DateTime d ? d.Date : DateTime.Today;
    }

    private CCompra LerCompra()
    {
        return new CCompra
        {
            CodigoCompra = _compraAtual,
            CodigoCliente = (pkCliente.SelectedItem as CCliente)?.CodigoCliente ?? 0,
            DataCompra = LerData()
        };
    }

    private CItemCompra LerItem(bool exigeCodigo)
    {
        int codigoItem = 0;
        if (exigeCodigo && !int.TryParse(txCodigoItem.Text, out codigoItem))
            throw new ValidacaoException("Selecione um item na lista.");

        string qtdTexto = (txQuantidade.Text ?? string.Empty).Trim();
        if (!int.TryParse(qtdTexto, out int qtd))
            throw new ValidacaoException("Informe uma quantidade válida (número inteiro).");

        return new CItemCompra
        {
            CodigoItem = codigoItem,
            CodigoCompra = _compraAtual,
            CodigoProduto = (pkProduto.SelectedItem as CProduto)?.CodigoProduto ?? 0,
            Quantidade = qtd
        };
    }

    private void LimparCompra()
    {
        _compraAtual = 0;
        txCodigoCompra.Text = string.Empty;
        pkCliente.SelectedItem = null;
        dpData.Date = DateTime.Today;
        lbTotal.Text = 0m.ToString("C");
        lbCompraSelecionada.Text = "Nenhuma compra selecionada. Inclua ou selecione uma compra.";
        lbCompraSelecionada.TextColor = Colors.DarkOrange;
        cvCompras.SelectedItem = null;
        _itens.Clear();
        LimparItem();
    }

    private void LimparItem()
    {
        txCodigoItem.Text = string.Empty;
        pkProduto.SelectedItem = null;
        txQuantidade.Text = string.Empty;
        cvItens.SelectedItem = null;
    }

    // Executa uma ação tratando os erros de validação e de banco
    private async Task Executar(Func<Task> acao)
    {
        try
        {
            await acao();
        }
        catch (ValidacaoException ex)
        {
            await DisplayAlertAsync("Validação", ex.Message, "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro", ex.Message, "OK");
        }
    }

    // ===================== CRUD COMPRA =====================
    private async void btConsultarCompra_Clicked(object sender, EventArgs e)
    {
        if (!int.TryParse(txCodigoCompra.Text, out int codigo))
        {
            await DisplayAlertAsync("Erro", "Informe um código de compra válido.", "OK");
            return;
        }
        await Executar(() => CarregarCompra(codigo));
    }

    private void btNovaCompra_Clicked(object sender, EventArgs e) => LimparCompra();

    private async void btIncluirCompra_Clicked(object sender, EventArgs e)
    {
        await Executar(async () =>
        {
            var compra = LerCompra();
            int codigo = await _compraService.Inserir(compra);
            await DisplayAlertAsync("Sucesso",
                $"Compra nº {codigo} criada! Agora adicione os itens.", "OK");
            await CarregarCompras();
            await CarregarCompra(codigo);
        });
    }

    private async void btAlterarCompra_Clicked(object sender, EventArgs e)
    {
        if (_compraAtual <= 0)
        {
            await DisplayAlertAsync("Erro", "Selecione uma compra para alterar.", "OK");
            return;
        }

        await Executar(async () =>
        {
            await _compraService.Alterar(LerCompra());
            await DisplayAlertAsync("Sucesso", "Compra alterada!", "OK");
            await CarregarCompras();
            await CarregarCompra(_compraAtual);
        });
    }

    private async void btExcluirCompra_Clicked(object sender, EventArgs e)
    {
        if (_compraAtual <= 0)
        {
            await DisplayAlertAsync("Erro", "Selecione uma compra para excluir.", "OK");
            return;
        }

        bool confirma = await DisplayAlertAsync("Confirmação",
            $"Excluir a compra nº {_compraAtual} e todos os seus itens?\nOs produtos voltarão para o estoque.",
            "Sim", "Não");
        if (!confirma) return;

        await Executar(async () =>
        {
            await _compraService.Excluir(_compraAtual);
            await DisplayAlertAsync("Sucesso", "Compra excluída!", "OK");
            LimparCompra();
            await CarregarProdutos();
            await CarregarCompras();
        });
    }

    // ===================== CRUD ITEM COMPRA =====================
    private async void btIncluirItem_Clicked(object sender, EventArgs e)
    {
        await Executar(async () =>
        {
            await _itemService.Inserir(LerItem(exigeCodigo: false));
            await AtualizarAposItem();
        });
    }

    private async void btAlterarItem_Clicked(object sender, EventArgs e)
    {
        await Executar(async () =>
        {
            await _itemService.Alterar(LerItem(exigeCodigo: true));
            await DisplayAlertAsync("Sucesso", "Item alterado!", "OK");
            await AtualizarAposItem();
        });
    }

    private async void btExcluirItem_Clicked(object sender, EventArgs e)
    {
        if (!int.TryParse(txCodigoItem.Text, out int codigoItem))
        {
            await DisplayAlertAsync("Erro", "Selecione um item na lista para excluir.", "OK");
            return;
        }

        bool confirma = await DisplayAlertAsync("Confirmação",
            $"Excluir o item {codigoItem}? O produto voltará para o estoque.", "Sim", "Não");
        if (!confirma) return;

        await Executar(async () =>
        {
            await _itemService.Excluir(codigoItem);
            await AtualizarAposItem();
        });
    }

    private void btLimparItem_Clicked(object sender, EventArgs e) => LimparItem();

    // ===================== LISTAS =====================
    private async void sbBusca_TextChanged(object sender, TextChangedEventArgs e)
        => await CarregarCompras();

    private async void cvCompras_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is CCompraView c)
        {
            LimparItem();
            await Executar(() => CarregarCompra(c.CodigoCompra));
        }
    }

    private void cvItens_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is CItemCompraView i)
        {
            txCodigoItem.Text = i.CodigoItem.ToString();
            pkProduto.SelectedItem = _produtos.FirstOrDefault(p => p.CodigoProduto == i.CodigoProduto);
            txQuantidade.Text = i.Quantidade.ToString();
        }
    }
}
