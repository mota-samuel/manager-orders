using TiuDri.Application.Impressao;
using TiuDri.Communication.Enums;
using TiuDri.Communication.Responses;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Impressao;
using TiuDri.Domain.Services.Relogio;
using TiuDri.Domain.Services.UsuarioLogado;
using TipoDocumento = TiuDri.Domain.Enums.TipoDocumento;

namespace TiuDri.UnitTests.Utilitarios;

/// <summary>Guarda o que seria impresso. Cada documento vai para a impressora 1, salvo o que for definido em <see cref="Impressoras"/>.</summary>
public class ServicoFalso : IServicoImpressao
{
    public List<(TipoDocumento Tipo, Cupom Cupom)> Impressos { get; } = [];
    public Dictionary<TipoDocumento, int> Impressoras { get; } = [];
    public Task<int> ColunasPara(TipoDocumento tipo) => Task.FromResult(48);
    public Task<int?> ImpressoraPara(TipoDocumento tipo) => Task.FromResult<int?>(Impressoras.GetValueOrDefault(tipo, 1));
    public Task<ResponseImpressaoJson> Imprimir(TipoDocumento tipo, Cupom cupom)
    {
        Impressos.Add((tipo, cupom));
        return Task.FromResult(new ResponseImpressaoJson(StatusImpressao.Impresso, "Impresso em Teste."));
    }
    public Task<ResponseImpressaoJson> ImprimirEm(Impressora impressora, Cupom cupom, string nomeDocumento) => throw new NotImplementedException();
}

public class UsuarioFalso : IUsuarioLogado
{
    public Dispositivo Obter() => Dispositivo.Registrar("Ana", "token", null, null, new DateTime(2026, 12, 6, 20, 0, 0));
    public bool Local { get; set; }
    public bool Gerente { get; set; }
    public bool Caixa { get; set; }
}

public class RelogioFalso : IRelogio
{
    public DateTime Agora => new(2026, 12, 6, 20, 30, 0);
}
