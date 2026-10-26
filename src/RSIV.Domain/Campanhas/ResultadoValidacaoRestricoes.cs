namespace RSIV.Domain.Campanhas;

public record MotivoRejeicao(string Codigo, string Mensagem);

public record ResultadoValidacaoRestricoes(bool Aprovado, IReadOnlyList<MotivoRejeicao> Motivos);
