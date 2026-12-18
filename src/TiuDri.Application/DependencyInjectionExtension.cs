using Microsoft.Extensions.DependencyInjection;
using TiuDri.Application.Impressao;

namespace TiuDri.Application;

public static class DependencyInjectionExtension
{
    public static void AddApplication(this IServiceCollection services)
    {
        AddServicos(services);
        AddUseCases(services);
    }

    private static void AddServicos(IServiceCollection services)
    {
        services.AddScoped<IServicoImpressao, ServicoImpressao>();
        services.AddScoped<IImpressorDeComanda, ImpressorDeComanda>();
    }

    private static void AddUseCases(IServiceCollection services)
    {
        services.AddScoped<TiuDri.Application.UseCases.Dispositivos.ObterDispositivoAtual.IObterDispositivoAtualUseCase, TiuDri.Application.UseCases.Dispositivos.ObterDispositivoAtual.ObterDispositivoAtualUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Dispositivos.ListarDispositivos.IListarDispositivosUseCase, TiuDri.Application.UseCases.Dispositivos.ListarDispositivos.ListarDispositivosUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Dispositivos.AtualizarDispositivo.IAtualizarDispositivoUseCase, TiuDri.Application.UseCases.Dispositivos.AtualizarDispositivo.AtualizarDispositivoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Dispositivos.RemoverDispositivo.IRemoverDispositivoUseCase, TiuDri.Application.UseCases.Dispositivos.RemoverDispositivo.RemoverDispositivoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Cardapio.ObterCardapio.IObterCardapioUseCase, TiuDri.Application.UseCases.Cardapio.ObterCardapio.ObterCardapioUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Categorias.ListarCategorias.IListarCategoriasUseCase, TiuDri.Application.UseCases.Categorias.ListarCategorias.ListarCategoriasUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Categorias.CriarCategoria.ICriarCategoriaUseCase, TiuDri.Application.UseCases.Categorias.CriarCategoria.CriarCategoriaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Categorias.AtualizarCategoria.IAtualizarCategoriaUseCase, TiuDri.Application.UseCases.Categorias.AtualizarCategoria.AtualizarCategoriaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Categorias.ExcluirCategoria.IExcluirCategoriaUseCase, TiuDri.Application.UseCases.Categorias.ExcluirCategoria.ExcluirCategoriaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Ingredientes.ListarIngredientes.IListarIngredientesUseCase, TiuDri.Application.UseCases.Ingredientes.ListarIngredientes.ListarIngredientesUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Ingredientes.CriarIngrediente.ICriarIngredienteUseCase, TiuDri.Application.UseCases.Ingredientes.CriarIngrediente.CriarIngredienteUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Ingredientes.AtualizarIngrediente.IAtualizarIngredienteUseCase, TiuDri.Application.UseCases.Ingredientes.AtualizarIngrediente.AtualizarIngredienteUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Ingredientes.ExcluirIngrediente.IExcluirIngredienteUseCase, TiuDri.Application.UseCases.Ingredientes.ExcluirIngrediente.ExcluirIngredienteUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Adicionais.ListarAdicionais.IListarAdicionaisUseCase, TiuDri.Application.UseCases.Adicionais.ListarAdicionais.ListarAdicionaisUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Adicionais.CriarAdicional.ICriarAdicionalUseCase, TiuDri.Application.UseCases.Adicionais.CriarAdicional.CriarAdicionalUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Adicionais.AtualizarAdicional.IAtualizarAdicionalUseCase, TiuDri.Application.UseCases.Adicionais.AtualizarAdicional.AtualizarAdicionalUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Adicionais.ExcluirAdicional.IExcluirAdicionalUseCase, TiuDri.Application.UseCases.Adicionais.ExcluirAdicional.ExcluirAdicionalUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Produtos.ListarProdutos.IListarProdutosUseCase, TiuDri.Application.UseCases.Produtos.ListarProdutos.ListarProdutosUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Produtos.CriarProduto.ICriarProdutoUseCase, TiuDri.Application.UseCases.Produtos.CriarProduto.CriarProdutoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Produtos.AtualizarProduto.IAtualizarProdutoUseCase, TiuDri.Application.UseCases.Produtos.AtualizarProduto.AtualizarProdutoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Produtos.ExcluirProduto.IExcluirProdutoUseCase, TiuDri.Application.UseCases.Produtos.ExcluirProduto.ExcluirProdutoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.ObterPainel.IObterPainelUseCase, TiuDri.Application.UseCases.Comandas.ObterPainel.ObterPainelUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.ObterHistorico.IObterHistoricoUseCase, TiuDri.Application.UseCases.Comandas.ObterHistorico.ObterHistoricoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.AbrirComanda.IAbrirComandaUseCase, TiuDri.Application.UseCases.Comandas.AbrirComanda.AbrirComandaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.ObterComanda.IObterComandaUseCase, TiuDri.Application.UseCases.Comandas.ObterComanda.ObterComandaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.Cozinha.IObterTempoDeCozinhaUseCase, TiuDri.Application.UseCases.Comandas.Cozinha.ObterTempoDeCozinhaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.Cozinha.IMarcarProntoUseCase, TiuDri.Application.UseCases.Comandas.Cozinha.MarcarProntoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.AlterarLocalComanda.IAlterarLocalComandaUseCase, TiuDri.Application.UseCases.Comandas.AlterarLocalComanda.AlterarLocalComandaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.AdicionarItem.IAdicionarItemUseCase, TiuDri.Application.UseCases.Comandas.AdicionarItem.AdicionarItemUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.EditarItem.IEditarItemUseCase, TiuDri.Application.UseCases.Comandas.EditarItem.EditarItemUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.RemoverItem.IRemoverItemUseCase, TiuDri.Application.UseCases.Comandas.RemoverItem.RemoverItemUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.EnviarParaCozinha.IEnviarParaCozinhaUseCase, TiuDri.Application.UseCases.Comandas.EnviarParaCozinha.EnviarParaCozinhaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.ReimprimirPedido.IReimprimirPedidoUseCase, TiuDri.Application.UseCases.Comandas.ReimprimirPedido.ReimprimirPedidoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.ImprimirPreConta.IImprimirPreContaUseCase, TiuDri.Application.UseCases.Comandas.ImprimirPreConta.ImprimirPreContaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.FecharComanda.IFecharComandaUseCase, TiuDri.Application.UseCases.Comandas.FecharComanda.FecharComandaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Acesso.IInfoAcessoUseCase, TiuDri.Application.UseCases.Acesso.InfoAcessoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Acesso.IPrimeiroGerenteUseCase, TiuDri.Application.UseCases.Acesso.PrimeiroGerenteUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Acesso.IEntrarUseCase, TiuDri.Application.UseCases.Acesso.EntrarUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Acesso.ISituacaoAcessoUseCase, TiuDri.Application.UseCases.Acesso.SituacaoAcessoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Acesso.ISairUseCase, TiuDri.Application.UseCases.Acesso.SairUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Acesso.IListarPedidosAcessoUseCase, TiuDri.Application.UseCases.Acesso.ListarPedidosAcessoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Acesso.IResponderPedidoAcessoUseCase, TiuDri.Application.UseCases.Acesso.ResponderPedidoAcessoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Pessoas.IListarPessoasUseCase, TiuDri.Application.UseCases.Pessoas.ListarPessoasUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Pessoas.ISalvarPessoaUseCase, TiuDri.Application.UseCases.Pessoas.SalvarPessoaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Pessoas.IRemoverPessoaUseCase, TiuDri.Application.UseCases.Pessoas.RemoverPessoaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Pessoas.IDesconectarPessoaUseCase, TiuDri.Application.UseCases.Pessoas.DesconectarPessoaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Pix.IObterPixUseCase, TiuDri.Application.UseCases.Pix.ObterPixUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Pix.IAtualizarPixUseCase, TiuDri.Application.UseCases.Pix.AtualizarPixUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Pix.IGerarCobrancaPixUseCase, TiuDri.Application.UseCases.Pix.GerarCobrancaPixUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Pix.IImprimirCobrancaPixUseCase, TiuDri.Application.UseCases.Pix.ImprimirCobrancaPixUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Mesas.ObterPedidoCelular.IObterPedidoCelularUseCase, TiuDri.Application.UseCases.Mesas.ObterPedidoCelular.ObterPedidoCelularUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Mesas.AtualizarPedidoCelular.IAtualizarPedidoCelularUseCase, TiuDri.Application.UseCases.Mesas.AtualizarPedidoCelular.AtualizarPedidoCelularUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Mesas.ObterQrCodes.IObterQrCodesUseCase, TiuDri.Application.UseCases.Mesas.ObterQrCodes.ObterQrCodesUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Mesas.ObterMesaCliente.IObterMesaClienteUseCase, TiuDri.Application.UseCases.Mesas.ObterMesaCliente.ObterMesaClienteUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Mesas.FazerPedidoCliente.IFazerPedidoClienteUseCase, TiuDri.Application.UseCases.Mesas.FazerPedidoCliente.FazerPedidoClienteUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Mesas.ChamarAtendente.IChamarAtendenteUseCase, TiuDri.Application.UseCases.Mesas.ChamarAtendente.ChamarAtendenteUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Mesas.AtenderChamado.IAtenderChamadoUseCase, TiuDri.Application.UseCases.Mesas.AtenderChamado.AtenderChamadoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.DescartarComanda.IDescartarComandaUseCase, TiuDri.Application.UseCases.Comandas.DescartarComanda.DescartarComandaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.ReceberItens.IReceberItensUseCase, TiuDri.Application.UseCases.Comandas.ReceberItens.ReceberItensUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.ReimprimirComprovante.IReimprimirComprovanteUseCase, TiuDri.Application.UseCases.Comandas.ReimprimirComprovante.ReimprimirComprovanteUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Comandas.CancelarComanda.ICancelarComandaUseCase, TiuDri.Application.UseCases.Comandas.CancelarComanda.CancelarComandaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Configuracoes.ObterConfiguracao.IObterConfiguracaoUseCase, TiuDri.Application.UseCases.Configuracoes.ObterConfiguracao.ObterConfiguracaoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Configuracoes.ObterAcessoRede.IObterAcessoRedeUseCase, TiuDri.Application.UseCases.Configuracoes.ObterAcessoRede.ObterAcessoRedeUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Configuracoes.AtualizarConfiguracao.IAtualizarConfiguracaoUseCase, TiuDri.Application.UseCases.Configuracoes.AtualizarConfiguracao.AtualizarConfiguracaoUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Impressoras.ListarImpressoras.IListarImpressorasUseCase, TiuDri.Application.UseCases.Impressoras.ListarImpressoras.ListarImpressorasUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Impressoras.ListarImpressorasDoSistema.IListarImpressorasDoSistemaUseCase, TiuDri.Application.UseCases.Impressoras.ListarImpressorasDoSistema.ListarImpressorasDoSistemaUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Impressoras.CriarImpressora.ICriarImpressoraUseCase, TiuDri.Application.UseCases.Impressoras.CriarImpressora.CriarImpressoraUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Impressoras.AtualizarImpressora.IAtualizarImpressoraUseCase, TiuDri.Application.UseCases.Impressoras.AtualizarImpressora.AtualizarImpressoraUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Impressoras.ExcluirImpressora.IExcluirImpressoraUseCase, TiuDri.Application.UseCases.Impressoras.ExcluirImpressora.ExcluirImpressoraUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.Impressoras.TestarImpressora.ITestarImpressoraUseCase, TiuDri.Application.UseCases.Impressoras.TestarImpressora.TestarImpressoraUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.DestinosImpressao.ListarDestinos.IListarDestinosUseCase, TiuDri.Application.UseCases.DestinosImpressao.ListarDestinos.ListarDestinosUseCase>();
        services.AddScoped<TiuDri.Application.UseCases.DestinosImpressao.AtualizarDestinos.IAtualizarDestinosUseCase, TiuDri.Application.UseCases.DestinosImpressao.AtualizarDestinos.AtualizarDestinosUseCase>();
    }
}
