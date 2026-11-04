using SQLApp.Model;
using SQLApp.ModelView;
using System.Collections.ObjectModel;

namespace SQLApp.View;

public partial class ClientePage : ContentPage
{
    private readonly CClienteService _service = new();
    private readonly ObservableCollection<CCliente> _lista = new();

    public ClientePage()
    {
        InitializeComponent();
        cvClientes.ItemsSource = _lista;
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

    // Monta o objeto a partir do formulário (conversão de tipos).
    // As regras de negócio ficam no back-end (CClienteService).
    private CCliente LerFormulario(bool exigeCodigo)
    {
        int codigo = 0;
        if (exigeCodigo && !int.TryParse(txCodigo.Text, out codigo))
            throw new ValidacaoException("Selecione um cliente na lista ou informe um código válido.");

        string rgTexto = (txRG.Text ?? string.Empty).Trim();
        if (rgTexto.Length == 0)
            throw new ValidacaoException("Informe o RG.");
        if (!long.TryParse(rgTexto, out long rg))
            throw new ValidacaoException("O RG deve conter somente números.");

        return new CCliente
        {
            CodigoCliente = codigo,
            Nome = txNome.Text ?? string.Empty,
            RG = rg,
            Telefone = txTelefone.Text ?? string.Empty
        };
    }

    private void PreencherFormulario(CCliente c)
    {
        txCodigo.Text = c.CodigoCliente.ToString();
        txNome.Text = c.Nome;
        txRG.Text = c.RG.ToString();
        txTelefone.Text = c.Telefone;
    }

    private void LimparFormulario()
    {
        txCodigo.Text = string.Empty;
        txNome.Text = string.Empty;
        txRG.Text = string.Empty;
        txTelefone.Text = string.Empty;
        cvClientes.SelectedItem = null;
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
            var c = await _service.ObterPorCodigo(codigo);
            if (c == null)
            {
                await DisplayAlertAsync("Aviso", "Cliente não encontrado.", "OK");
                return;
            }
            PreencherFormulario(c);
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
            var c = LerFormulario(exigeCodigo: false);
            await _service.Inserir(c);
            await DisplayAlertAsync("Sucesso", $"Cliente cadastrado! Código: {c.CodigoCliente}", "OK");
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
            var c = LerFormulario(exigeCodigo: true);
            await _service.Alterar(c);
            await DisplayAlertAsync("Sucesso", "Cliente alterado!", "OK");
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
            await DisplayAlertAsync("Erro", "Selecione um cliente para excluir.", "OK");
            return;
        }

        bool confirma = await DisplayAlertAsync("Confirmação",
            $"Deseja excluir o cliente {codigo}?", "Sim", "Não");
        if (!confirma) return;

        try
        {
            await _service.Excluir(codigo);
            await DisplayAlertAsync("Sucesso", "Cliente excluído!", "OK");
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

    private void cvClientes_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is CCliente c)
            PreencherFormulario(c);
    }
}
