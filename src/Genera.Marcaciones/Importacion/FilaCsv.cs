namespace Genera.Marcaciones.Importacion;

public sealed record FilaCsv(int NumeroLinea, IReadOnlyList<string> Campos);
