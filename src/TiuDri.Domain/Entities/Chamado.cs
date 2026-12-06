using TiuDri.Domain.Enums;

namespace TiuDri.Domain.Entities;

/// <summary>Cliente tocou em "Chamar garçom" ou "Pedir a conta" no celular. Fica no painel até alguém atender.</summary>
public class Chamado : Entidade
{
    public int Mesa { get; private set; }
    public TipoChamado Tipo { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime? AtendidoEm { get; private set; }
    public string? AtendidoPor { get; private set; }
    public bool Pendente => AtendidoEm == null;

    private Chamado() { }

    public Chamado(int mesa, TipoChamado tipo, DateTime agora)
    {
        Mesa = mesa;
        Tipo = tipo;
        CriadoEm = agora;
    }

    public void Atender(string por, DateTime agora)
    {
        if (!Pendente) return;
        AtendidoEm = agora;
        AtendidoPor = por;
    }
}
