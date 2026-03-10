using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace compiladorDoc
{
    public class Token
    {
        public string Tipo { get; set; }
        public string Valor { get; set; }
        public int Posicion { get; set; }
        public override string ToString() => $"{Tipo}: '{Valor}' (pos: {Posicion})";
    }

    public class Parrafo
    {
        public List<Token> Tokens { get; set; } = new List<Token>();
        public int NumeroLinea { get; set; }
        public string TextoCompleto => string.Join(" ", Tokens.Select(t => t.Valor));
    }

    public class Entidad
    {
        public string Tipo { get; set; }
        public string Valor { get; set; }
        public int Posicion { get; set; }
        public string Contexto { get; set; }
        public override string ToString() => $"{Tipo}: '{Valor}'";
    }

    public class AnalisisResult
    {
        public TipoEntrada TipoEntrada { get; set; }
        public DateTime FechaAnalisis { get; set; } = DateTime.Now;
        public string TextoOriginal { get; set; }
        public string Titulo { get; set; }
        public List<string> PalabrasClave { get; set; } = new();
        public Dictionary<string, int> FrecuenciaPalabras { get; set; } = new();
        public string TemaPrincipal { get; set; }
        public Intencion Intencion { get; set; }
        public double ConfianzaIntencion { get; set; }
        public Sentimiento Sentimiento { get; set; }
        public double PuntuacionSentimiento { get; set; }
        public int NumeroParrafos { get; set; }
        public int NumeroTokens { get; set; }
        public bool EsPregunta { get; set; }
        public bool EsUrgente { get; set; }
        public List<Entidad> Entidades { get; set; } = new();
        public Dictionary<string, int> ConteoEntidades { get; set; } = new();
        public TipoDocumento Clasificacion { get; set; }
        public double ConfianzaClasificacion { get; set; }
        public List<TipoDocumento> ClasificacionesAlternativas { get; set; } = new();
        public List<string> Verbos { get; set; } = new();
        public List<string> Sugerencias { get; set; } = new();
        public string RespuestaSugerida { get; set; }
        public string ResumenAutomatico { get; set; }

        // Nuevas propiedades
        public string IdiomaDetectado { get; set; } = "Desconocido";
        public double NivelComplejidad { get; set; } // Fórmula Fernández Huerta (0-100, 100=fácil)
        public Dictionary<string, double> TfIdfPalabras { get; set; } = new(); // Para temas avanzados
        public string NubePalabras { get; set; } // Representación textual
    }

    public class ConversacionResult : AnalisisResult
    {
        public List<AnalisisResult> MensajesIndividuales { get; set; } = new();
        public int TotalParticipantes { get; set; }
        public Dictionary<string, int> ParticipacionPorUsuario { get; set; } = new();
        public List<string> LineaTiempo { get; set; } = new();
        public string TonoConversacion { get; set; }
    }

}
