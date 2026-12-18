using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Repositories;

public interface IDispositivoRepository
{
    /// <summary>Só leitura (identificação a cada requisição).</summary>
    Task<Dispositivo?> PorToken(string token);
    /// <summary>Para alterar (sair, situação do pedido de acesso).</summary>
    Task<Dispositivo?> PorTokenParaAlterar(string token);
    Task<Dispositivo?> PorId(int id);
    Task<List<Dispositivo>> Listar();
    Task<List<Dispositivo>> DaPessoa(int pessoaId);
    Task<List<Dispositivo>> Pendentes();
    Task Adicionar(Dispositivo dispositivo);
    void Remover(Dispositivo dispositivo);
    /// <summary>O "Caixa" do computador do sistema (cria na primeira vez).</summary>
    Task<Dispositivo> ComputadorDoCaixa(DateTime agora);
    /// <summary>Grava o último acesso direto no banco (sem carregar o aparelho).</summary>
    Task MarcarAcesso(int id, DateTime agora);
}
