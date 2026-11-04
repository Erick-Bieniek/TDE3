using SQLApp.Model;
using SQLApp.ModelView;
using System.Collections.ObjectModel;
using System.Globalization;

namespace SQLApp.View;

public partial class ProdutoPage : ContentPage
{
    private readonly CProdutoService _service = new();
    private readonly ObservableCollection<CProduto> _lista = new();

    public ProdutoPage()
    {
        InitializeComponent();
        cvProdutos.ItemsSource = _lista;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CarregarLista();
    }

    private async Task CarregarLista()
    {
        try
        {
            var dados = string.IsNullOrWhiteSpace(sbBusca.Text)
                ? await _service.Listar()
                : await _service.BuscarPorNome(sbBusca.Text);

            _lista.Clear();
            dados.ForEach(_lista.Add);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro", ex.Message, "OK");
        }
    }

    // Aceita "12,50" ou "12.50"
    private static bool TentarLerDecimal(string? texto, out decimal valor)
    {
        texto = (texto ?? string.Empty).Trim().Replace("R$", "").Trim().Replace(',', '.');
        return decimal.TryParse(texto, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                                CultureInfo.InvariantCulture, out valor);
    }

    private CProduto LerFormulario(bool exigeCodigo)
    {
        int codigo = 0;
        if (exigeCodigo && !int.TryParse(txCodigo.Text, out codigo))
            throw new ValidacaoException("Selecione um produto na lista ou informe um código válido.");

        if (!TentarLerDecimal(txPreco.Text, out decimal preco))
            throw new ValidacaoException("Informe um preço válido. Ex.: 12,50");

        if (!int.TryParse((txEstoque.Text ?? string.Empty).Trim(), out int estoque))
            throw new ValidacaoException("Informe uma quantidade em estoque válida (número inteiro).");

        return new CProduto
        {
            CodigoProduto = codigo,
            NomeProduto = txNome.Text ?? string.Empty,
            Tipo = txTipo.Text ?? string.Empty,
            Preco = preco,
            QtdEstoque = estoque
        };
    }

    private void PreencherFormulario(CProduto p)
    {
        txCodigo.Text = p.CodigoProduto.ToString();
        txNome.Text = p.NomeProduto;
        txTipo.Text = p.Tipo;
        txPreco.Text = p.Preco.ToString("0.00", CultureInfo.GetCultureInfo("pt-BR"));
        txEstoque.Text = p.QtdEstoque.ToString();
    }

    private void LimparFormulario()
    {
        txCodigo.Text = string.Empty;
        txNome.Text = string.Empty;
        txTipo.Text = string.Empty;
        txPreco.Text = string.Empty;
        txEstoque.Text = string.Empty;
        cvProdutos.SelectedItem = null;
    }

    private async void btConsultar_Clicked(object sender, EventArgs e)
    {
        if (!int.TryParse(txCodigo.Text, out int codigo))
        {
            await DisplayAlertAsync("Erro", "Informe um código válido.", "OK");
            return;
        }

        try
        {
            var p = await _service.ObterPorCodigo(codigo);
            if (p == null)
            {
                await DisplayAlertAsync("Aviso", "Produto não encontrado.", "OK");
                return;
            }
            PreencherFormulario(p);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro", ex.Message, "OK");
        }
    }

    private void btLimpar_Clicked(object sender, EventArgs e) => LimparFormulario();

    private async void btIncluir_Clicked(object sender, EventArgs e)
    {
        try
        {
            var p = LerFormulario(exigeCodigo: false);
            await _service.Inserir(p);
            await DisplayAlertAsync("Sucesso", $"Produto cadastrado! Código: {p.CodigoProduto}", "OK");
            LimparFormulario();
            await CarregarLista();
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

    private async void btAlterar_Clicked(object sender, EventArgs e)
    {
        try
        {
            var p = LerFormulario(exigeCodigo: true);
            await _service.Alterar(p);
            await DisplayAlertAsync("Sucesso", "Produto alterado!", "OK");
            LimparFormulario();
            await CarregarLista();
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

    private async void btExcluir_Clicked(object sender, EventArgs e)
    {
        if (!int.TryParse(txCodigo.Text, out int codigo))
        {
            await DisplayAlertAsync("Erro", "Selecione um produto para excluir.", "OK");
            return;
        }

        bool confirma = await DisplayAlertAsync("Confirmação",
            $"Deseja excluir o produto {codigo}?", "Sim", "Não");
        if (!confirma) return;

        try
        {
            await _service.Excluir(codigo);
            await DisplayAlertAsync("Sucesso", "Produto excluído!", "OK");
            LimparFormulario();
            await CarregarLista();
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

    private async void sbBusca_TextChanged(object sender, TextChangedEventArgs e)
        => await CarregarLista();

    private void cvProdutos_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is CProduto p)
            PreencherFormulario(p);
    }
}
