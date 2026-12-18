using System.Security.Cryptography;

namespace TiuDri.Application.UseCases.Acesso;

public record ResultadoEntrada(ResponseSituacaoAcessoJson Situacao, string Token);

public interface IInfoAcessoUseCase { Task<ResponseInfoAcessoJson> Execute(bool local); }
public interface IPrimeiroGerenteUseCase
{
    Task<ResultadoEntrada> Execute(RequestPessoaJson request, string? tokenAtual, string? ip, string? userAgent, bool local);
}
public interface IEntrarUseCase
{
    Task<ResultadoEntrada> Execute(RequestEntrarJson request, string? tokenAtual, string? ip, string? userAgent, bool local);
}
public interface ISituacaoAcessoUseCase { Task<ResponseSituacaoAcessoJson> Execute(string? token); }
public interface ISairUseCase { Task Execute(string? token); }
public interface IListarPedidosAcessoUseCase { Task<List<ResponsePedidoAcessoJson>> Execute(); }
public interface IResponderPedidoAcessoUseCase { Task Execute(int id, bool aprovar); }

internal static class Aprovadores
{
    public const string PorPin = "PIN";
    public const string ComputadorDoCaixa = "Computador do caixa";

    /// <summary>
    /// Equipe: caixa ou gerente aprovam. Caixa: gerente. Gerente: só um gerente no computador do caixa
    /// (um celular gerente perdido não abre a porta para outros gerentes).
    /// </summary>
    public static bool PodeAprovar(IUsuarioLogado usuario, Dispositivo pedido) => pedido.Nivel switch
    {
        NivelAcesso.Equipe => usuario.Caixa,
        NivelAcesso.Caixa => usuario.Gerente,
        _ => usuario.GerenteNoCaixa,
    };
}

/// <summary>Tela de entrada: os nomes cadastrados (sem telefone: a rede é a mesma dos clientes).</summary>
public class InfoAcessoUseCase(IPessoaRepository pessoas) : IInfoAcessoUseCase
{
    public async Task<ResponseInfoAcessoJson> Execute(bool local)
    {
        var ativas = (await pessoas.Listar()).Where(p => p.Ativa).ToList();
        return new(local, ativas.Select(p => new ResponsePessoaAcessoJson(p.Id, p.Nome, p.TemPin)).ToList(),
            local && !ativas.Any(EhGerenteComPin));
    }

    internal static bool EhGerenteComPin(Pessoa p) => p.Ativa && p.Nivel == NivelAcesso.Gerente && p.TemPin;
}

/// <summary>
/// Primeira instalação (ou nenhum gerente ativo): no computador do caixa, cadastra o primeiro gerente
/// com PIN e já entra com ele. Depois disso, gerente só entra escolhendo o nome e digitando o PIN.
/// </summary>
public class PrimeiroGerenteUseCase(IPessoaRepository pessoas, IDispositivoRepository dispositivos, IUnitOfWork unitOfWork,
    IRelogio relogio) : IPrimeiroGerenteUseCase
{
    public async Task<ResultadoEntrada> Execute(RequestPessoaJson request, string? tokenAtual, string? ip, string? userAgent, bool local)
    {
        if (!local) throw new AcessoNegadoException(MensagensDeErro.PRIMEIRO_GERENTE_SO_NO_CAIXA);
        if ((await pessoas.Listar()).Any(InfoAcessoUseCase.EhGerenteComPin))
            throw new RegraDeNegocioException(MensagensDeErro.JA_EXISTE_GERENTE);
        var agora = relogio.Agora;
        var gerente = Pessoa.Cadastrar(request.Nome, request.Telefone, NivelAcesso.Gerente, request.Pin, agora);
        await pessoas.Adicionar(gerente);
        if (!string.IsNullOrEmpty(tokenAtual) && await dispositivos.PorTokenParaAlterar(tokenAtual) is { } antigo)
            dispositivos.Remover(antigo);
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var dispositivo = Dispositivo.DaPessoa(gerente, token, ip, userAgent, agora, Aprovadores.PorPin);
        await dispositivos.Adicionar(dispositivo);
        await unitOfWork.Commit();
        return new(SituacaoAcessoUseCase.Descrever(dispositivo, agora), token);
    }
}

/// <summary>
/// Aparelho novo escolhe o nome. PIN certo (caixa/gerente): entra direto. Equipe no computador do caixa: entra direto.
/// Sem PIN: o aparelho fica pendente até o caixa (ou um gerente) aprovar.
/// </summary>
public class EntrarUseCase(IPessoaRepository pessoas, IDispositivoRepository dispositivos, IUnitOfWork unitOfWork,
    IRelogio relogio, INotificador notificador) : IEntrarUseCase
{
    public async Task<ResultadoEntrada> Execute(RequestEntrarJson request, string? tokenAtual, string? ip, string? userAgent, bool local)
    {
        var pessoa = await pessoas.PorId(request.PessoaId);
        if (pessoa is not { Ativa: true }) throw new NotFoundException(MensagensDeErro.PESSOA_NAO_ENCONTRADA);
        var agora = relogio.Agora;

        string? aprovadoPor = null;
        // No computador do caixa a equipe entra direto (só a tela de pedidos); caixa e gerente, só com PIN.
        if (local && pessoa.Nivel == NivelAcesso.Equipe) aprovadoPor = Aprovadores.ComputadorDoCaixa;
        else if (!string.IsNullOrWhiteSpace(request.Pin) && pessoa.TemPin)
        {
            switch (pessoa.ConferirPin(request.Pin, agora))
            {
                case ResultadoPin.Certo:
                    aprovadoPor = Aprovadores.PorPin;
                    break;
                case ResultadoPin.Errado:
                    await unitOfWork.Commit();   // guarda a tentativa errada
                    throw new RegraDeNegocioException(string.Format(MensagensDeErro.PIN_ERRADO, pessoa.TentativasRestantes));
                default:
                    await unitOfWork.Commit();
                    throw new RegraDeNegocioException(MensagensDeErro.PIN_BLOQUEADO);
            }
        }

        // O mesmo navegador entrando de novo (outro nome, pedido expirado): o registro antigo sai.
        if (!string.IsNullOrEmpty(tokenAtual) && await dispositivos.PorTokenParaAlterar(tokenAtual) is { } antigo)
            dispositivos.Remover(antigo);

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var dispositivo = Dispositivo.DaPessoa(pessoa, token, ip, userAgent, agora, aprovadoPor);
        await dispositivos.Adicionar(dispositivo);
        await unitOfWork.Commit();
        if (aprovadoPor is null) notificador.Publicar(Eventos.Acessos);
        return new(SituacaoAcessoUseCase.Descrever(dispositivo, agora), token);
    }
}

/// <summary>O celular que pediu acesso pergunta de tempos em tempos se já foi aprovado.</summary>
public class SituacaoAcessoUseCase(IDispositivoRepository dispositivos, IRelogio relogio) : ISituacaoAcessoUseCase
{
    public async Task<ResponseSituacaoAcessoJson> Execute(string? token)
    {
        if (string.IsNullOrEmpty(token) || await dispositivos.PorToken(token) is not { } d) return new("Nenhum");
        if (!d.Ativo) return new("Recusado", d.Nome);
        return Descrever(d, relogio.Agora);
    }

    internal static ResponseSituacaoAcessoJson Descrever(Dispositivo d, DateTime agora) =>
        new(d.Expirado(agora) ? "Expirado" : d.Situacao.ToString(), d.Nome);
}

/// <summary>"Sair / trocar de usuário": o aparelho esquece quem estava usando.</summary>
public class SairUseCase(IDispositivoRepository dispositivos, IUnitOfWork unitOfWork) : ISairUseCase
{
    public async Task Execute(string? token)
    {
        if (string.IsNullOrEmpty(token) || await dispositivos.PorTokenParaAlterar(token) is not { } d) return;
        dispositivos.Remover(d);
        await unitOfWork.Commit();
    }
}

public class ListarPedidosAcessoUseCase(IDispositivoRepository dispositivos, IUsuarioLogado usuario, IRelogio relogio)
    : IListarPedidosAcessoUseCase
{
    public async Task<List<ResponsePedidoAcessoJson>> Execute()
    {
        var agora = relogio.Agora;
        return (await dispositivos.Pendentes()).Where(d => d.Pendente(agora))
            .Select(d => new ResponsePedidoAcessoJson(d.Id, d.Nome, d.Nivel.ParaComunicacao(), d.UserAgent, d.PedidoEm ?? d.CriadoEm,
                Aprovadores.PodeAprovar(usuario, d)))
            .ToList();
    }
}

public class ResponderPedidoAcessoUseCase(IDispositivoRepository dispositivos, IUsuarioLogado usuario, IUnitOfWork unitOfWork,
    IRelogio relogio, INotificador notificador) : IResponderPedidoAcessoUseCase
{
    public async Task Execute(int id, bool aprovar)
    {
        var d = await dispositivos.PorId(id) ?? throw new NotFoundException(MensagensDeErro.APARELHO_NAO_ENCONTRADO);
        if (!Aprovadores.PodeAprovar(usuario, d))
            throw new AcessoNegadoException(d.Nivel == NivelAcesso.Gerente ? MensagensDeErro.SO_CAIXA_APROVA_GERENTE : MensagensDeErro.SO_GERENTE_APROVA);
        if (aprovar) d.Aprovar(usuario.Obter().Nome, relogio.Agora);
        else d.Recusar();
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Acessos);   // some o aviso nos outros aparelhos que podiam aprovar
    }
}
