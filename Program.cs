namespace compiladorDoc
{
    public enum TipoEntrada
{
    DOCUMENTO_COMPLETO,    // Archivo con múltiples párrafos
    FRASE_SIMPLE,          // Una frase corta
    CONVERSACION            // Múltiples frases/intercambios
}

public enum TipoDocumento
{
    CONTRATO, FACTURA, NOTICIA, INFORME, CORREO,
    CURRICULUM, TECNICO, CIENTIFICO, DESCONOCIDO,
    MENSAJE, TWEET, CHAT, NOTA      // Nuevos tipos para frases
}

public enum Intencion
{
    SALUDO, PREGUNTA, ORDEN, DUDA, AFIRMACION,
    QUEJA, PETICION, INFORMACION, DESPEDIDA, INDETERMINADA
}

public enum Sentimiento
{
    MUY_POSITIVO, POSITIVO, NEUTRAL, NEGATIVO, MUY_NEGATIVO
}
}