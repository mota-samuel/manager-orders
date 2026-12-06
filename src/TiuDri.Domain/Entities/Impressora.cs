using TiuDri.Domain.Comum;
using TiuDri.Domain.Enums;
using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.Domain.Entities;

public class Impressora : Entidade
{
    public string Nome { get; private set; } = "";
    public TipoImpressora Tipo { get; private set; }
    /// <summary>Windows: nome da impressora no Windows. Rede: "ip:porta". Arquivo: pasta. Serial: "COM5".</summary>
    public string Destino { get; private set; } = "";
    /// <summary>Caracteres por linha. TM-T20X com papel de 80 mm = 48.</summary>
    public int Colunas { get; private set; } = 48;
    /// <summary>Use se os acentos saírem errados.</summary>
    public bool RemoverAcentos { get; private set; }
    public bool CortarPapel { get; private set; } = true;
    /// <summary>
    /// Impressoras genéricas de 58 mm (JP-58H, POS-58...) costumam vir no "modo chinês": os acentos saem
    /// como ideogramas. Ligado, o sistema manda o comando que desliga esse modo antes de imprimir.
    /// </summary>
    public bool ModoGenerico { get; private set; }

    private Impressora() { }

    public Impressora(string nome, TipoImpressora tipo, string destino, int colunas, bool removerAcentos, bool cortarPapel,
        bool modoGenerico = false)
        => Atualizar(nome, tipo, destino, colunas, removerAcentos, cortarPapel, modoGenerico);

    /// <summary>Impressora "de mentira" que grava os cupons em arquivos (criada na instalação).</summary>
    public static Impressora DeTeste(int id) => new("Teste (arquivo)", TipoImpressora.Arquivo, "impressoes", 48, false, true) { Id = id };

    public void Atualizar(string nome, TipoImpressora tipo, string destino, int colunas, bool removerAcentos, bool cortarPapel,
        bool modoGenerico)
    {
        if (!Enum.IsDefined(tipo)) throw new RegraDeNegocioException(MensagensDeErro.TIPO_IMPRESSORA_INVALIDO);
        if (colunas is < 20 or > 80) throw new RegraDeNegocioException(MensagensDeErro.COLUNAS_INVALIDAS);
        Nome = Guarda.Texto(nome, 60, MensagensDeErro.NOME_OBRIGATORIO);
        Destino = Guarda.Texto(destino, 260, MensagensDeErro.DESTINO_IMPRESSORA_OBRIGATORIO);
        Tipo = tipo;
        Colunas = colunas;
        RemoverAcentos = removerAcentos;
        CortarPapel = cortarPapel;
        ModoGenerico = modoGenerico;
    }
}
