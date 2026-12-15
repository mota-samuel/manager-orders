namespace TiuDri.Application.UseCases.Pessoas;

public interface IListarPessoasUseCase { Task<List<ResponsePessoaJson>> Execute(); }
public interface ISalvarPessoaUseCase { Task<ResponseIdJson> Execute(int? id, RequestPessoaJson request); }
public interface IRemoverPessoaUseCase { Task Execute(int id); }
/// <summary>Tira o acesso de todos os aparelhos da pessoa (celular perdido, trocou de aparelho).</summary>
public interface IDesconectarPessoaUseCase { Task<int> Execute(int id); }

internal static class RegrasPessoas
{
    /// <summary>Gerente no celular cadastra e altera a equipe; caixa e gerente, só no computador do caixa.</summary>
    public static void ConferirPermissao(IUsuarioLogado usuario, params NivelAcesso[] niveis)
    {
        if (!usuario.Local && niveis.Any(n => n != NivelAcesso.Equipe))
            throw new AcessoNegadoException(MensagensDeErro.PESSOAS_CAIXA_GERENTE_SO_NO_CAIXA);
    }

    public static bool EhEu(IUsuarioLogado usuario, int pessoaId) => !usuario.Local && usuario.Obter().PessoaId == pessoaId;
}

public class ListarPessoasUseCase(IPessoaRepository pessoas, IDispositivoRepository dispositivos, IRelogio relogio) : IListarPessoasUseCase
{
    public async Task<List<ResponsePessoaJson>> Execute()
    {
        var aparelhos = (await dispositivos.Listar()).Where(d => d.PessoaId is not null && d.Situacao == SituacaoAparelho.Aprovado)
            .GroupBy(d => d.PessoaId!.Value).ToDictionary(g => g.Key, g => g.ToList());
        var agora = relogio.Agora;
        return (await pessoas.Listar()).Select(p =>
        {
            var deles = aparelhos.GetValueOrDefault(p.Id) ?? [];
            return new ResponsePessoaJson(p.Id, p.Nome, p.Telefone, p.Nivel.ParaComunicacao(), p.Ativa, p.TemPin,
                deles.Count, deles.Max(d => d.UltimoAcesso ?? d.AprovadoEm), p.Bloqueada(agora));
        }).ToList();
    }
}

public class SalvarPessoaUseCase(IPessoaRepository pessoas, IDispositivoRepository dispositivos, IUsuarioLogado usuario,
    IUnitOfWork unitOfWork, IRelogio relogio) : ISalvarPessoaUseCase
{
    public async Task<ResponseIdJson> Execute(int? id, RequestPessoaJson request)
    {
        var nivel = request.Nivel.ParaDominio();
        if (id is null)
        {
            RegrasPessoas.ConferirPermissao(usuario, nivel);
            var nova = Pessoa.Cadastrar(request.Nome, request.Telefone, nivel, request.Pin, relogio.Agora);
            await pessoas.Adicionar(nova);
            await unitOfWork.Commit();
            return new(nova.Id);
        }

        var pessoa = await pessoas.PorId(id.Value) ?? throw new NotFoundException(MensagensDeErro.PESSOA_NAO_ENCONTRADA);
        RegrasPessoas.ConferirPermissao(usuario, pessoa.Nivel, nivel);
        if (!request.Ativa && RegrasPessoas.EhEu(usuario, pessoa.Id))
            throw new RegraDeNegocioException(MensagensDeErro.NAO_PODE_DESATIVAR_A_SI_MESMO);
        var estavaAtiva = pessoa.Ativa;
        pessoa.Atualizar(request.Nome, request.Telefone, nivel, request.Ativa, request.Pin);
        // Os aparelhos da pessoa seguem o nome, o nível e o bloqueio dela.
        foreach (var d in await dispositivos.DaPessoa(pessoa.Id))
        {
            d.Vincular(pessoa);
            if (estavaAtiva != pessoa.Ativa) d.Ativar(pessoa.Ativa);
        }
        await unitOfWork.Commit();
        return new(pessoa.Id);
    }
}

public class RemoverPessoaUseCase(IPessoaRepository pessoas, IUsuarioLogado usuario, IUnitOfWork unitOfWork) : IRemoverPessoaUseCase
{
    public async Task Execute(int id)
    {
        var pessoa = await pessoas.PorId(id) ?? throw new NotFoundException(MensagensDeErro.PESSOA_NAO_ENCONTRADA);
        RegrasPessoas.ConferirPermissao(usuario, pessoa.Nivel);
        if (RegrasPessoas.EhEu(usuario, id)) throw new RegraDeNegocioException(MensagensDeErro.NAO_PODE_DESATIVAR_A_SI_MESMO);
        pessoas.Remover(pessoa);   // os aparelhos dela saem junto
        await unitOfWork.Commit();
    }
}

public class DesconectarPessoaUseCase(IPessoaRepository pessoas, IDispositivoRepository dispositivos, IUsuarioLogado usuario,
    IUnitOfWork unitOfWork) : IDesconectarPessoaUseCase
{
    public async Task<int> Execute(int id)
    {
        var pessoa = await pessoas.PorId(id) ?? throw new NotFoundException(MensagensDeErro.PESSOA_NAO_ENCONTRADA);
        // Os próprios aparelhos (celular perdido) a pessoa desconecta de qualquer lugar.
        if (!RegrasPessoas.EhEu(usuario, id)) RegrasPessoas.ConferirPermissao(usuario, pessoa.Nivel);
        var meu = usuario.Obter().Id;
        var removidos = (await dispositivos.DaPessoa(id)).Where(d => d.Id != meu).ToList();   // quem clicou continua dentro
        removidos.ForEach(dispositivos.Remover);
        await unitOfWork.Commit();
        return removidos.Count;
    }
}
