using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Requests;

/// <param name="Chave">Vazia = desliga o Pix.</param>
/// <param name="Nome">Nome do recebedor como está no banco.</param>
public record RequestPixJson(TipoChavePix Tipo, string? Chave, string? Nome, string? Cidade);
