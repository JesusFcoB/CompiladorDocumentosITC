using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace compiladorDoc
{ // CLASE PARA LOS TOKENS (unidades léxicas)
    public class Token
    {
        public string Tipo { get; set; }      // "PALABRA", "NUMERO", "SIGNO"
        public string Valor { get; set; }     // El texto real
        public int Posicion { get; set; }     // Dónde aparece en el documento

        public override string ToString() => $"{Tipo}: '{Valor}' (pos: {Posicion})";
    }

    // CLASE PARA LOS PÁRRAFOS (unidades sintácticas)
    public class Parrafo
    {
        public List<Token> Tokens { get; set; } = new List<Token>();
        public int NumeroLinea { get; set; }

        // Para obtener el texto completo del párrafo
        public string TextoCompleto => string.Join(" ", Tokens.Select(t => t.Valor));
    }

    // CLASE PARA LAS ENTIDADES (NER - Named Entity Recognition)
    public class Entidad
    {
        public string Tipo { get; set; }      // PERSONA, LUGAR, ORGANIZACION, FECHA, EMAIL, URL, etc.
        public string Valor { get; set; }     // El texto de la entidad
        public int Posicion { get; set; }     // Posición en el texto
        public string Contexto { get; set; }  // La frase donde aparece

        public override string ToString() => $"{Tipo}: '{Valor}'";
    }
    // Modelo base para cualquier entrada
    public class AnalisisResult
        {   
            public TipoEntrada TipoEntrada { get; set; }
            public DateTime FechaAnalisis { get; set; } = DateTime.Now;

            // Información general
            public string TextoOriginal { get; set; }
            public string Titulo { get; set; }
            public List<string> PalabrasClave { get; set; } = new();
            public Dictionary<string, int> FrecuenciaPalabras { get; set; } = new();

            // Análisis semántico
            public string TemaPrincipal { get; set; }
            public Intencion Intencion { get; set; }
            public double ConfianzaIntencion { get; set; }
            public Sentimiento Sentimiento { get; set; }
            public double PuntuacionSentimiento { get; set; } // -1 a 1

            // Estructura
            public int NumeroParrafos { get; set; }
            public int NumeroTokens { get; set; }
            public bool EsPregunta { get; set; }
            public bool EsUrgente { get; set; }

            // Entidades
            public List<Entidad> Entidades { get; set; } = new();
            public Dictionary<string, int> ConteoEntidades { get; set; } = new();

            // Clasificación
            public TipoDocumento Clasificacion { get; set; }
            public double ConfianzaClasificacion { get; set; }
            public List<TipoDocumento> ClasificacionesAlternativas { get; set; } = new();

            // Para frases/conversaciones
            public List<string> Verbos { get; set; } = new();
            public List<string> Sugerencias { get; set; } = new();
            public string RespuestaSugerida { get; set; }

            // Resumen
            public string ResumenAutomatico { get; set; }
        }

        // Para análisis de conversaciones completas
        public class ConversacionResult : AnalisisResult
        {
            public List<AnalisisResult> MensajesIndividuales { get; set; } = new();
            public int TotalParticipantes { get; set; }
            public Dictionary<string, int> ParticipacionPorUsuario { get; set; } = new();
            public List<string> LineaTiempo { get; set; } = new();
            public string TonoConversacion { get; set; }
        }
    
}
