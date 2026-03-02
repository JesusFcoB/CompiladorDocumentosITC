using compiladorDoc;
using GroupDocs.Parser; // Asegúrate de tener esta referencia para extraer texto de documentos  
using GroupDocs.Parser.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace compiladorDoc
{
    public class CompiladorUniversal
    {
       
        private readonly bool _modoDebug;

        #region Palabras clave y patrones para análisis
        // Palabras vacías (stop words)
        private readonly HashSet<string> _stopWords = new()
        {
            "el", "la", "los", "las", "un", "una", "unos", "unas", "y", "e", "o", "u",
            "de", "del", "a", "ante", "bajo", "con", "contra", "desde", "en", "entre",
            "hacia", "hasta", "mediante", "para", "por", "según", "sin", "so", "sobre",
            "tras", "lo", "le", "les", "me", "te", "se", "nos", "os"
        };

        // Verbos comunes
        private readonly HashSet<string> _verbosComunes = new()
        {
            "ser", "estar", "haber", "tener", "hacer", "poder", "decir", "ir", "ver",
            "dar", "saber", "querer", "llegar", "pasar", "deber", "poner", "parecer",
            "quedar", "creer", "hablar", "llevar", "dejar", "seguir", "encontrar",
            "llamar", "venir", "pensar", "salir", "volver", "tomar", "conocer", "vivir",
            "sentir", "tratar", "mirar", "contar", "empezar", "esperar", "buscar",
            "necesitar", "comprar", "trabajar", "estudiar", "leer", "escribir",
            "aprender", "enseñar", "ayudar", "enviar", "recibir", "comprar", "vender"
        };

        // Palabras de urgencia
        private readonly HashSet<string> _palabrasUrgencia = new()
        {
            "urgente", "inmediato", "ya", "rápido", "pronto", "ahora mismo",
            "emergencia", "importante", "critical", "asap", "urgency", "urge"
        };

        // Patrones para intenciones
        private readonly Dictionary<Intencion, Regex> _patronesIntencion = new()
        {
            [Intencion.SALUDO] = new Regex(@"^(hola|buenos días|buenas tardes|buenas noches|hey|qué tal|saludos|buenas)", RegexOptions.IgnoreCase),
            [Intencion.PREGUNTA] = new Regex(@"^(qué|quién|cuándo|dónde|por qué|cómo|cuál|cuánto|me puedes decir|sabes|conoces)", RegexOptions.IgnoreCase),
            [Intencion.ORDEN] = new Regex(@"^(necesito|quiero|debes|tienes que|haz|busca|envía|manda|compra|llama|exijo)", RegexOptions.IgnoreCase),
            [Intencion.DUDA] = new Regex(@"(no sé|no estoy seguro|tal vez|quizás|a lo mejor|dudo|incierto|probablemente)"),
            [Intencion.QUEJA] = new Regex(@"(mal|peor|terrible|horrible|queja|problema|error|fallo|no funciona|no sirve)"),
            [Intencion.PETICION] = new Regex(@"(podrías|puedes|ayúdame|necesito ayuda|me ayudas|por favor|te agradecería)"),
            [Intencion.DESPEDIDA] = new Regex(@"^(adiós|chao|hasta luego|nos vemos|bye|hasta pronto|me voy)"),
            [Intencion.INFORMACION] = new Regex(@"(información|info|datos|detalles|características|especificaciones)")
        };
        #endregion
        public CompiladorUniversal(bool modoDebug = false)
        {
            _modoDebug = modoDebug;
        }

        // Método principal: detecta automáticamente el tipo de entrada
        public AnalisisResult Compilar(string entrada)
        {
            if (File.Exists(entrada))
            {
                return CompilarDocumento(entrada);
            }
            else
            {
                return CompilarFrase(entrada);
            }
        }

        #region Métodos específicos para cada tipo de entrada
        public AnalisisResult CompilarDocumento(string filePath)
        {
            if (_modoDebug) Console.WriteLine("Detectado: DOCUMENTO COMPLETO");

            string textoCompleto = ExtraerTexto(filePath);
            return ProcesarTexto(textoCompleto, TipoEntrada.DOCUMENTO_COMPLETO);
        }

        public AnalisisResult CompilarFrase(string frase)
        {
            if (_modoDebug) Console.WriteLine("💬 Detectado: FRASE SIMPLE");
            return ProcesarTexto(frase, TipoEntrada.FRASE_SIMPLE);
        }

        public ConversacionResult CompilarConversacion(List<string> mensajes)
        {
            if (_modoDebug) Console.WriteLine("💭 Detectado: CONVERSACIÓN");

            var resultado = new ConversacionResult
            {
                TipoEntrada = TipoEntrada.CONVERSACION,
                TextoOriginal = string.Join("\n", mensajes),
                MensajesIndividuales = new List<AnalisisResult>()
            };

            // Analizar cada mensaje individualmente
            foreach (var mensaje in mensajes)
            {
                resultado.MensajesIndividuales.Add(ProcesarTexto(mensaje, TipoEntrada.FRASE_SIMPLE));
            }

            // Analizar la conversación completa
            var textoCompleto = string.Join(" ", mensajes);
            var analisisGlobal = ProcesarTexto(textoCompleto, TipoEntrada.CONVERSACION);

            // Copiar propiedades globales
            resultado.TemaPrincipal = analisisGlobal.TemaPrincipal;
            resultado.PalabrasClave = analisisGlobal.PalabrasClave;
            resultado.Sentimiento = analisisGlobal.Sentimiento;
            resultado.Intencion = Intencion.INFORMACION;
            resultado.ResumenAutomatico = GenerarResumenConversacion(resultado.MensajesIndividuales);
            resultado.TonoConversacion = DeterminarTonoConversacion(resultado.MensajesIndividuales);

            return resultado;
        }
        #endregion

        #region Método central de procesamiento de texto
        private AnalisisResult ProcesarTexto(string texto, TipoEntrada tipoEntrada)
        {
            var resultado = new AnalisisResult
            {
                TipoEntrada = tipoEntrada,
                TextoOriginal = texto
            };

            // FASE 1: Análisis Léxico
            var tokens = Tokenizar(texto);
            resultado.NumeroTokens = tokens.Count;

            // FASE 2: Análisis Sintáctico
            var parrafos = AnalizarParrafos(tokens);
            resultado.NumeroParrafos = parrafos.Count;

            // FASE 3: Análisis Semántico Básico
            resultado.FrecuenciaPalabras = CalcularFrecuenciaPalabras(tokens);
            resultado.PalabrasClave = ExtraerPalabrasClave(resultado.FrecuenciaPalabras);
            resultado.Verbos = ExtraerVerbos(tokens);
            resultado.EsPregunta = DetectarSiEsPregunta(texto);
            resultado.EsUrgente = DetectarUrgencia(texto);

            // FASE 4: Detectar Intención
            var deteccionIntencion = DetectarIntencion(texto);
            resultado.Intencion = deteccionIntencion.Item1;
            resultado.ConfianzaIntencion = deteccionIntencion.Item2;

            // FASE 5: Análisis de Sentimiento
            var sentimiento = AnalizarSentimiento(texto);
            resultado.Sentimiento = sentimiento.Item1;
            resultado.PuntuacionSentimiento = sentimiento.Item2;

            // FASE 6: Extraer Entidades
            resultado.Entidades = ExtraerEntidades(texto);
            resultado.ConteoEntidades = resultado.Entidades
                .GroupBy(e => e.Tipo)
                .ToDictionary(g => g.Key, g => g.Count());

            // FASE 7: Determinar Tema
            resultado.TemaPrincipal = DeterminarTema(resultado.PalabrasClave, resultado.Verbos);

            // FASE 8: Clasificar
            var clasificacion = ClasificarEntrada(resultado);
            resultado.Clasificacion = clasificacion.Item1;
            resultado.ConfianzaClasificacion = clasificacion.Item2;

            // FASE 9: Generar Título
            resultado.Titulo = GenerarTitulo(resultado);

            // FASE 10: Generar Sugerencias
            resultado.Sugerencias = GenerarSugerencias(resultado);
            resultado.RespuestaSugerida = SugerirRespuesta(resultado);

            // FASE 11: Generar Resumen
            resultado.ResumenAutomatico = GenerarResumen(resultado);

            return resultado;
        }
        #endregion

        #region Estructuras de datos para resultados
        // ===== MÉTODOS DE ANÁLISIS =====

        private List<Token> Tokenizar(string texto)
        {
            var tokens = new List<Token>();
            int posicion = 0;

            while (posicion < texto.Length)
            {
                char c = texto[posicion];

                if (char.IsLetter(c))
                {
                    int inicio = posicion;
                    while (posicion < texto.Length && char.IsLetter(texto[posicion]))
                        posicion++;

                    tokens.Add(new Token
                    {
                        Tipo = "PALABRA",
                        Valor = texto.Substring(inicio, posicion - inicio),
                        Posicion = inicio
                    });
                }
                else if (char.IsDigit(c))
                {
                    int inicio = posicion;
                    while (posicion < texto.Length && char.IsDigit(texto[posicion]))
                        posicion++;

                    tokens.Add(new Token
                    {
                        Tipo = "NUMERO",
                        Valor = texto.Substring(inicio, posicion - inicio),
                        Posicion = inicio
                    });
                }
                else if (char.IsWhiteSpace(c))
                {
                    posicion++;
                }
                else
                {
                    tokens.Add(new Token
                    {
                        Tipo = "SIGNO",
                        Valor = c.ToString(),
                        Posicion = posicion
                    });
                    posicion++;
                }
            }

            return tokens;
        }

        private List<Parrafo> AnalizarParrafos(List<Token> tokens)
        {
            var parrafos = new List<Parrafo>();
            var parrafoActual = new Parrafo { NumeroLinea = 1 };

            foreach (var token in tokens)
            {
                parrafoActual.Tokens.Add(token);

                if (token.Valor == "." || token.Valor == "!" || token.Valor == "?" ||
                    token.Valor == "\n" || token.Valor == "\r")
                {
                    if (parrafoActual.Tokens.Count > 1)
                    {
                        parrafos.Add(parrafoActual);
                        parrafoActual = new Parrafo { NumeroLinea = parrafos.Count + 1 };
                    }
                }
            }

            if (parrafoActual.Tokens.Any())
                parrafos.Add(parrafoActual);

            return parrafos;
        }

        private Dictionary<string, int> CalcularFrecuenciaPalabras(List<Token> tokens)
        {
            var frecuencias = new Dictionary<string, int>();

            foreach (var token in tokens.Where(t => t.Tipo == "PALABRA"))
            {
                string palabra = token.Valor.ToLower();

                if (palabra.Length > 2 && !_stopWords.Contains(palabra))
                {
                    if (!frecuencias.ContainsKey(palabra))
                        frecuencias[palabra] = 0;
                    frecuencias[palabra]++;
                }
            }

            return frecuencias;
        }
        #endregion

        #region Elementos de análisis semántico y clasificación
        private List<string> ExtraerPalabrasClave(Dictionary<string, int> frecuencias, int cantidad = 10)
        {
            return frecuencias
                .OrderByDescending(kvp => kvp.Value)
                .Take(cantidad)
                .Select(kvp => kvp.Key)
                .ToList();
        }

        private List<string> ExtraerVerbos(List<Token> tokens)
        {
            return tokens
                .Where(t => t.Tipo == "PALABRA" && _verbosComunes.Contains(t.Valor.ToLower()))
                .Select(t => t.Valor.ToLower())
                .Distinct()
                .ToList();
        }

        private bool DetectarSiEsPregunta(string texto)
        {
            return texto.TrimEnd().EndsWith("?") ||
                   texto.ToLower().StartsWith("qué") ||
                   texto.ToLower().StartsWith("cómo") ||
                   texto.ToLower().StartsWith("dónde") ||
                   texto.ToLower().StartsWith("cuándo") ||
                   texto.ToLower().StartsWith("por qué");
        }

        private bool DetectarUrgencia(string texto)
        {
            return _palabrasUrgencia.Any(p => texto.ToLower().Contains(p));
        }

        private Tuple<Intencion, double> DetectarIntencion(string texto)
        {
            double maxPuntuacion = 0;
            Intencion intencionDetectada = Intencion.INDETERMINADA;

            foreach (var patron in _patronesIntencion)
            {
                var match = patron.Value.Match(texto);
                if (match.Success)
                {
                    double puntuacion = 1.0;

                    // Ajustar puntuación según la longitud del match
                    if (match.Length > 5) puntuacion += 0.2;
                    if (match.Index == 0) puntuacion += 0.3;

                    if (puntuacion > maxPuntuacion)
                    {
                        maxPuntuacion = puntuacion;
                        intencionDetectada = patron.Key;
                    }
                }
            }

            // Si termina con ?, es probablemente pregunta
            if (texto.TrimEnd().EndsWith("?") && maxPuntuacion < 0.5)
            {
                return Tuple.Create(Intencion.PREGUNTA, 0.7);
            }

            return Tuple.Create(intencionDetectada, maxPuntuacion);
        }

        private Tuple<Sentimiento, double> AnalizarSentimiento(string texto)
        {
            var palabrasPositivas = new Dictionary<string, double>
            {
                ["bueno"] = 0.8,
                ["excelente"] = 1.0,
                ["genial"] = 0.9,
                ["fantástico"] = 1.0,
                ["feliz"] = 0.8,
                ["contento"] = 0.7,
                ["alegre"] = 0.7,
                ["mejor"] = 0.6,
                ["gracias"] = 0.8,
                ["perfecto"] = 1.0,
                ["maravilloso"] = 1.0,
                ["increíble"] = 0.9
            };

            var palabrasNegativas = new Dictionary<string, double>
            {
                ["mal"] = -0.7,
                ["malo"] = -0.8,
                ["terrible"] = -1.0,
                ["horrible"] = -1.0,
                ["triste"] = -0.8,
                ["enojado"] = -0.8,
                ["problema"] = -0.6,
                ["error"] = -0.6,
                ["peor"] = -0.9,
                ["odio"] = -1.0,
                ["queja"] = -0.6,
                ["fallo"] = -0.7
            };

            double puntuacion = 0;
            int contador = 0;
            string textoLower = texto.ToLower();

            foreach (var palabra in palabrasPositivas)
            {
                if (textoLower.Contains(palabra.Key))
                {
                    puntuacion += palabra.Value;
                    contador++;
                }
            }

            foreach (var palabra in palabrasNegativas)
            {
                if (textoLower.Contains(palabra.Key))
                {
                    puntuacion += palabra.Value;
                    contador++;
                }
            }

            if (contador == 0)
                return Tuple.Create(Sentimiento.NEUTRAL, 0.0);

            double media = puntuacion / contador;

            Sentimiento sentimiento = media switch
            {
                > 0.5 => Sentimiento.MUY_POSITIVO,
                > 0.1 => Sentimiento.POSITIVO,
                < -0.5 => Sentimiento.MUY_NEGATIVO,
                < -0.1 => Sentimiento.NEGATIVO,
                _ => Sentimiento.NEUTRAL
            };

            return Tuple.Create(sentimiento, media);
        }

        private List<Entidad> ExtraerEntidades(string texto)
        {
            var entidades = new List<Entidad>();

            // Patrones de entidades
            var patrones = new Dictionary<string, Regex>
            {
                ["EMAIL"] = new Regex(@"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b"),
                ["URL"] = new Regex(@"https?:\/\/[^\s]+|www\.[^\s]+"),
                ["TELEFONO"] = new Regex(@"\+?\d{1,4}?[-.\s]?\(?\d{1,3}?\)?[-.\s]?\d{1,4}[-.\s]?\d{1,4}[-.\s]?\d{1,9}"),
                ["FECHA"] = new Regex(@"\b\d{1,2}[/-]\d{1,2}[/-]\d{2,4}\b|\b\d{1,2}\s+(?:enero|febrero|marzo|abril|mayo|junio|julio|agosto|septiembre|octubre|noviembre|diciembre)\s+\d{4}\b"),
                ["MONEDA"] = new Regex(@"\$\s?\d+(?:\.\d{2})?|\d+\s?(?:dólares|euros|pesos|€|USD|EUR)"),
                ["HORA"] = new Regex(@"\b\d{1,2}:\d{2}\s?(?:AM|PM|am|pm)?\b"),
                ["HASHTAG"] = new Regex(@"#\w+"),
                ["MENCION"] = new Regex(@"@\w+")
            };

            foreach (var patron in patrones)
            {
                var matches = patron.Value.Matches(texto);
                foreach (Match match in matches)
                {
                    entidades.Add(new Entidad
                    {
                        Tipo = patron.Key,
                        Valor = match.Value,
                        Posicion = match.Index,
                        Contexto = ObtenerContexto(texto, match.Index, 50)
                    });
                }
            }

            return entidades;
        }

        private string ObtenerContexto(string texto, int posicion, int longitud)
        {
            int inicio = Math.Max(0, posicion - longitud / 2);
            int fin = Math.Min(texto.Length, posicion + longitud / 2);
            return texto.Substring(inicio, fin - inicio).Trim();
        }

        private string DeterminarTema(List<string> palabrasClave, List<string> verbos)
        {
            if (!palabrasClave.Any() && !verbos.Any())
                return "indeterminado";

            var combinacion = new List<string>();
            combinacion.AddRange(verbos.Take(2));
            combinacion.AddRange(palabrasClave.Take(3));

            return string.Join(" ", combinacion);
        }

        private Tuple<TipoDocumento, double> ClasificarEntrada(AnalisisResult resultado)
        {
            // Clasificación específica para frases simples
            if (resultado.TipoEntrada == TipoEntrada.FRASE_SIMPLE)
            {
                if (resultado.Intencion == Intencion.SALUDO)
                    return Tuple.Create(TipoDocumento.MENSAJE, 0.9);
                if (resultado.Entidades.Any(e => e.Tipo == "HASHTAG"))
                    return Tuple.Create(TipoDocumento.TWEET, 0.8);
                if (resultado.NumeroParrafos == 1 && resultado.TextoOriginal.Length < 280)
                    return Tuple.Create(TipoDocumento.TWEET, 0.7);
                if (resultado.TextoOriginal.Contains("chat") || resultado.TextoOriginal.Contains("whatsapp"))
                    return Tuple.Create(TipoDocumento.CHAT, 0.8);
                return Tuple.Create(TipoDocumento.MENSAJE, 0.6);
            }

            // Clasificación para documentos completos
            var palabrasTipo = new Dictionary<TipoDocumento, HashSet<string>>
            {
                [TipoDocumento.CONTRATO] = new HashSet<string> { "cláusula", "contrato", "partes", "acuerdo", "firma" },
                [TipoDocumento.FACTURA] = new HashSet<string> { "factura", "total", "iva", "importe", "cliente" },
                [TipoDocumento.NOTICIA] = new HashSet<string> { "noticia", "periódico", "fuentes", "según", "informó" },
                [TipoDocumento.INFORME] = new HashSet<string> { "informe", "análisis", "resultados", "conclusión" },
                [TipoDocumento.CORREO] = new HashSet<string> { "estimado", "saludos", "adjunto", "recibido" },
                [TipoDocumento.CURRICULUM] = new HashSet<string> { "experiencia", "formación", "educación", "habilidades" }
            };

            double maxPuntuacion = 0;
            TipoDocumento mejorClasificacion = TipoDocumento.DESCONOCIDO;

            foreach (var tipo in palabrasTipo)
            {
                double puntuacion = resultado.PalabrasClave.Count(p => tipo.Value.Contains(p)) * 2;
                puntuacion += resultado.Entidades.Count(e => tipo.Value.Contains(e.Valor.ToLower()));

                if (puntuacion > maxPuntuacion)
                {
                    maxPuntuacion = puntuacion;
                    mejorClasificacion = tipo.Key;
                }
            }

            double confianza = maxPuntuacion > 0 ? Math.Min(100, maxPuntuacion * 10) : 0;
            return Tuple.Create(mejorClasificacion, confianza);
        }
        #endregion

        #region Generación de título, sugerencias, respuestas y resúmenes
        private string GenerarTitulo(AnalisisResult resultado)
        {
            if (resultado.TipoEntrada == TipoEntrada.FRASE_SIMPLE)
            {
                return resultado.TextoOriginal.Length > 50
                    ? resultado.TextoOriginal[..47] + "..."
                    : resultado.TextoOriginal;
            }

            // Para documentos, usar primeras palabras del texto REAL
            var oraciones = resultado.TextoOriginal.Split(new[] { '.', '!', '?' },
                                                          StringSplitOptions.RemoveEmptyEntries);

            if (oraciones.Any())
            {
                string primeraOracion = oraciones[0].Trim();
                if (primeraOracion.Length > 50)
                    return primeraOracion[..47] + "...";
                else if (!string.IsNullOrWhiteSpace(primeraOracion))
                    return primeraOracion;
            }

            // Fallback a palabras clave si no hay oraciones claras
            return resultado.PalabrasClave.Any()
                ? string.Join(" ", resultado.PalabrasClave.Take(5)).ToUpper()
                : "DOCUMENTO";
        }

        private List<string> GenerarSugerencias(AnalisisResult resultado)
        {
            var sugerencias = new List<string>();

            switch (resultado.Intencion)
            {
                case Intencion.PREGUNTA:
                    sugerencias.Add("¿Necesitas más información sobre este tema?");
                    sugerencias.Add("Puedo buscar detalles adicionales");
                    break;
                case Intencion.ORDEN:
                    sugerencias.Add("Procesando tu solicitud...");
                    break;
                case Intencion.QUEJA:
                    sugerencias.Add("Lamento el inconveniente. ¿Puedo ayudarte a resolverlo?");
                    break;
                case Intencion.SALUDO:
                    sugerencias.Add("¿En qué puedo ayudarte hoy?");
                    break;
                case Intencion.DUDA:
                    sugerencias.Add("Podemos resolverlo juntos. ¿Qué necesitas saber?");
                    break;
            }

            if (resultado.EsUrgente)
            {
                sugerencias.Insert(0, "⚠️ Esto parece URGENTE - Priorizando...");
            }

            if (resultado.Verbos.Contains("comprar") || resultado.Verbos.Contains("necesitar"))
            {
                sugerencias.Add("¿Quieres ver opciones disponibles?");
            }

            return sugerencias.Distinct().ToList();
        }

        private string SugerirRespuesta(AnalisisResult resultado)
        {
            if (resultado.ConfianzaIntencion < 0.5)
                return "¿Puedes ser más específico?";

            return resultado.Intencion switch
            {
                Intencion.SALUDO => "¡Hola! ¿Cómo estás?",
                Intencion.PREGUNTA => "Buena pregunta. Déjame pensar...",
                Intencion.ORDEN => "Claro, en eso estoy.",
                Intencion.QUEJA => "Lo siento mucho. Veamos cómo solucionarlo.",
                Intencion.PETICION => "Por supuesto, con gusto te ayudo.",
                Intencion.DUDA => "Entiendo tu duda. Aclaremos eso.",
                Intencion.DESPEDIDA => "¡Hasta luego! Que tengas un buen día.",
                _ => "Entendido. ¿Algo más?"
            };
        }

        private string GenerarResumen(AnalisisResult resultado)
        {
            if (resultado.TipoEntrada == TipoEntrada.FRASE_SIMPLE)
            {
                return resultado.TextoOriginal;
            }

            var partes = new List<string>();

            if (resultado.PalabrasClave.Any())
            {
                partes.Add($"Documento sobre {string.Join(", ", resultado.PalabrasClave.Take(3))}.");
            }

            partes.Add($"Contiene {resultado.NumeroParrafos} párrafos.");

            if (resultado.Entidades.Any())
            {
                var tiposEntidades = resultado.Entidades.Select(e => e.Tipo).Distinct();
                partes.Add($"Menciona {string.Join(", ", tiposEntidades)}.");
            }

            return string.Join(" ", partes);
        }

        private string GenerarResumenConversacion(List<AnalisisResult> mensajes)
        {
            var preguntas = mensajes.Count(m => m.Intencion == Intencion.PREGUNTA);
            var ordenes = mensajes.Count(m => m.Intencion == Intencion.ORDEN);
            var positivos = mensajes.Count(m => m.Sentimiento == Sentimiento.POSITIVO || m.Sentimiento == Sentimiento.MUY_POSITIVO);

            return $"Conversación de {mensajes.Count} mensajes. " +
                   $"{preguntas} preguntas, {ordenes} solicitudes. " +
                   $"Tono general: {(positivos > mensajes.Count / 2 ? "positivo" : "neutral")}.";
        }

        #endregion

        private string DeterminarTonoConversacion(List<AnalisisResult> mensajes)
        {
            if (mensajes.Any(m => m.EsUrgente)) return "urgente";
            if (mensajes.Count(m => m.Intencion == Intencion.PREGUNTA) > mensajes.Count * 0.5) return "inquisitivo";
            if (mensajes.Count(m => m.Intencion == Intencion.ORDEN) > mensajes.Count * 0.3) return "directivo";
            return "informal";
        }

        private string ExtraerTexto(string filePath)
        {
            try
            {
                Console.WriteLine($"📂 Usando GroupDocs.Parser para leer: {filePath}");

                if (!File.Exists(filePath))
                {
                    return $"ERROR: Archivo no encontrado en {filePath}";
                }

                using (Parser parser = new Parser(filePath))
                {
                    if (parser.Features.Text)
                    {
                        using (TextReader reader = parser.GetText())
                        {
                            if (reader != null)
                            {
                                string textoExtraido = reader.ReadToEnd();

                                Console.WriteLine($"✅ GroupDocs.Parser extrajo {textoExtraido.Length} caracteres");

                                // ===== NUEVO: LIMPIAR METADATOS =====
                                string textoLimpio = LimpiarMetadatos(textoExtraido);

                                Console.WriteLine($"🧹 Después de limpiar: {textoLimpio.Length} caracteres");
                                Console.WriteLine($"📝 Texto limpio: \"{textoLimpio}\"");

                                return textoLimpio;
                            }
                        }
                    }

                    return "El archivo no contiene texto extraíble";
                }
            }
            catch (Exception ex)
            {
                return $"ERROR con GroupDocs.Parser: {ex.Message}";
            }
        }

        // NUEVO MÉTODO PARA LIMPIAR METADATOS
        private string LimpiarMetadatos(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return texto;

            // Lista de palabras de metadatos a eliminar
            var metadatosComunes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "evaluation", "only", "created", "microsoft", "word", "office",
        "assessment", "test", "demo", "trial", "version", "document",
        "property", "metadata", "author", "company", "last modified",
        "created by", "modified by", "revision", "page", "section"
    };

            // Dividir en líneas y filtrar
            var lineas = texto.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var lineasLimpia = new List<string>();

            foreach (var linea in lineas)
            {
                string lineaTrim = linea.Trim();

                // Ignorar líneas vacías o muy cortas
                if (string.IsNullOrWhiteSpace(lineaTrim) || lineaTrim.Length < 3)
                    continue;

                // Ignorar líneas que son SOLO metadatos
                bool esSoloMetadato = true;
                var palabras = lineaTrim.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                foreach (var palabra in palabras)
                {
                    string palabraLimpia = palabra.Trim('.', ',', ';', ':').ToLower();
                    if (!metadatosComunes.Contains(palabraLimpia) && palabraLimpia.Length > 2)
                    {
                        esSoloMetadato = false;
                        break;
                    }
                }

                if (!esSoloMetadato || palabras.Length == 1)
                {
                    lineasLimpia.Add(lineaTrim);
                }
            }

            return string.Join(" ", lineasLimpia);
        
    }
    }
}



#region  Menu principal con modos y ejemplos de entradas
//MAIN 
namespace compiladorDoc
{
    class ProgramaPrincipal
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            var compilador = new CompiladorUniversal(modoDebug: true);

            while (true)
            {
                Console.Clear();
                Console.WriteLine("╔══════════════════════════════════════════════════════╗");
                Console.WriteLine("║   COMPILADOR UNIVERSAL DE DOCUMENTOS Y FRASES v3.0   ║");
                Console.WriteLine("║   (Analiza archivos, frases sueltas y conversaciones) ║");
                Console.WriteLine("╚══════════════════════════════════════════════════════╝\n");

                Console.WriteLine("📌 Elige modo de entrada:");
                Console.WriteLine("  1. Analizar archivo (documento)");
                Console.WriteLine("  2. Escribir frase simple");
                Console.WriteLine("  3. Simular conversación");
                Console.WriteLine("  4. Modo automático (detecta automáticamente)");
                Console.WriteLine("  5. Ejemplos predefinidos");
                Console.WriteLine("  0. Salir del programa\n");

                Console.Write("Opción (0-5): ");
                string opcion = Console.ReadLine();

                switch (opcion)
                {
                    case "0":
                        Console.WriteLine("\n¡Hasta luego! 👋");
                        return;

                    case "1":
                        ModoArchivo(compilador);
                        break;
                    case "2":
                        ModoFraseSimple(compilador);
                        break;
                    case "3":
                        ModoConversacion(compilador);
                        break;
                    case "4":
                        ModoAutomatico(compilador);
                        break;
                    case "5":
                        EjemplosPredefinidos(compilador);
                        break;
                    default:
                        Console.WriteLine("❌ Opción no válida");
                        break;
                }

                Console.WriteLine("\n⏎ Presiona cualquier tecla para volver al menú...");
                Console.ReadKey();
            }
        }

        static void ModoArchivo(CompiladorUniversal compilador)
        {
            Console.Write("\n📄 Ruta del archivo: ");
            string ruta = Console.ReadLine();

            if (!File.Exists(ruta))
            {
                Console.WriteLine("❌ Archivo no encontrado");
                return;
            }

            var resultado = compilador.CompilarDocumento(ruta);
            MostrarResultado(resultado);
        }

        static void ModoFraseSimple(CompiladorUniversal compilador)
        {
            Console.WriteLine("\n💬 Escribe tu frase (o 'salir' para terminar):\n");

            while (true)
            {
                Console.Write("> ");
                string frase = Console.ReadLine();

                if (frase?.ToLower() == "salir")
                    break;

                var resultado = compilador.CompilarFrase(frase);
                MostrarResultado(resultado);
                Console.WriteLine();
            }
        }

        static void ModoConversacion(CompiladorUniversal compilador)
        {
            Console.WriteLine("\n💭 Introduce mensajes (línea vacía para terminar):\n");

            var mensajes = new List<string>();
            int contador = 1;

            while (true)
            {
                Console.Write($"[{contador}] ");
                string mensaje = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(mensaje))
                    break;

                mensajes.Add(mensaje);
                contador++;
            }

            if (mensajes.Any())
            {
                var resultado = compilador.CompilarConversacion(mensajes);
                MostrarResultado(resultado);
            }
        }

        static void ModoAutomatico(CompiladorUniversal compilador)
        {
            Console.WriteLine("\n🤖 Modo automático - escribe cualquier cosa (archivo o texto):\n");

            while (true)
            {
                Console.Write("> ");
                string entrada = Console.ReadLine();

                if (entrada?.ToLower() == "salir")
                    break;

                var resultado = compilador.Compilar(entrada);
                MostrarResultado(resultado);
                Console.WriteLine();
            }
        }

        static void EjemplosPredefinidos(CompiladorUniversal compilador)
        {
            var ejemplos = new List<(string Tipo, string Contenido)>
            {
                ("📄 DOCUMENTO (CONTRATO)",
                 "CONTRATO DE TRABAJO\n\nEn Madrid, a 15 de enero de 2024\n\n" +
                 "Entre TECNOLOGÍAS AVANZADAS S.L. y Juan Pérez, se acuerda " +
                 "contrato indefinido con salario de 45.000 euros anuales."),

                ("💬 FRASE (PREGUNTA)",
                 "¿A qué hora es la reunión de mañana?"),

                ("💬 FRASE (URGENTE)",
                 "Necesito ayuda URGENTE con mi computadora, no enciende"),

                ("💬 FRASE (QUEJA)",
                 "El servicio es terrible, no funciona nada"),

                ("💬 FRASE (COMPRA)",
                 "Quiero comprar 3 entradas para el concierto del 25/12"),

                ("💭 CONVERSACIÓN",
                 "Usuario1: Hola, ¿cómo estás?\n" +
                 "Usuario2: Bien, ¿y tú?\n" +
                 "Usuario1: Necesito ayuda con un proyecto\n" +
                 "Usuario2: Claro, ¿qué necesitas?\n" +
                 "Usuario1: Tiene que ser para ayer, es urgente")
            };

            foreach (var ejemplo in ejemplos)
            {
                Console.WriteLine($"\n{ejemplo.Tipo}");
                Console.WriteLine(new string('═', 50));

                if (ejemplo.Tipo.Contains("CONVERSACIÓN"))
                {
                    var lineas = ejemplo.Contenido.Split('\n');
                    var mensajes = lineas.Select(l => l.Split(':').Last().Trim()).ToList();
                    var resultado = compilador.CompilarConversacion(mensajes);
                    MostrarResultado(resultado);
                }
                else if (ejemplo.Tipo.Contains("DOCUMENTO"))
                {
                    var resultado = compilador.CompilarFrase(ejemplo.Contenido);
                    MostrarResultado(resultado);
                }
                else
                {
                    var resultado = compilador.CompilarFrase(ejemplo.Contenido);
                    MostrarResultado(resultado);
                }
            }
        }

        static void MostrarResultado(AnalisisResult resultado)
        {
            Console.WriteLine($"\n📊 RESULTADO DEL ANÁLISIS:");
            Console.WriteLine(new string('─', 50));

            // Icono según tipo
            string iconoTipo = resultado.TipoEntrada switch
            {
                TipoEntrada.DOCUMENTO_COMPLETO => "📄",
                TipoEntrada.FRASE_SIMPLE => "💬",
                TipoEntrada.CONVERSACION => "💭",
                _ => "📌"
            };

            // Información básica
            Console.WriteLine($"{iconoTipo} Tipo: {resultado.TipoEntrada}");

            if (!string.IsNullOrEmpty(resultado.Titulo))
                Console.WriteLine($"📌 Título: {resultado.Titulo}");

            // Para conversaciones, mostrar resumen diferente
            if (resultado is ConversacionResult conv)
            {
                Console.WriteLine($"💭 Conversación de {conv.MensajesIndividuales.Count} mensajes");
                Console.WriteLine($"📊 Tono: {conv.TonoConversacion}");
                Console.WriteLine($"📝 Tema: {conv.TemaPrincipal}");
                Console.WriteLine($"😊 Sentimiento global: {conv.Sentimiento}");

                Console.WriteLine($"\n📋 Mensajes:");
                foreach (var msg in conv.MensajesIndividuales.Take(5))
                {
                    string emoji = msg.Sentimiento switch
                    {
                        Sentimiento.MUY_POSITIVO or Sentimiento.POSITIVO => "😊",
                        Sentimiento.MUY_NEGATIVO or Sentimiento.NEGATIVO => "😞",
                        _ => "😐"
                    };
                    Console.WriteLine($"  {emoji} {msg.TextoOriginal}");
                }
                return;
            }

            // Para documentos y frases
            Console.WriteLine($"📝 Longitud: {resultado.TextoOriginal.Length} caracteres, {resultado.NumeroParrafos} párrafos");

            // Clasificación
            string iconoClasif = resultado.Clasificacion switch
            {
                TipoDocumento.CONTRATO => "📜",
                TipoDocumento.FACTURA => "🧾",
                TipoDocumento.NOTICIA => "📰",
                TipoDocumento.INFORME => "📊",
                TipoDocumento.CORREO => "📧",
                TipoDocumento.CURRICULUM => "👔",
                TipoDocumento.TWEET => "🐦",
                TipoDocumento.MENSAJE => "💬",
                TipoDocumento.CHAT => "💭",
                TipoDocumento.NOTA => "📝",
                _ => "📄"
            };
            Console.WriteLine($"🏷️ Clasificación: {iconoClasif} {resultado.Clasificacion} ({resultado.ConfianzaClasificacion:F1}% confianza)");

            // Intención (para frases)
            if (resultado.TipoEntrada != TipoEntrada.DOCUMENTO_COMPLETO)
            {
                string iconoIntencion = resultado.Intencion switch
                {
                    Intencion.SALUDO => "👋",
                    Intencion.PREGUNTA => "❓",
                    Intencion.ORDEN => "⚡",
                    Intencion.QUEJA => "😠",
                    Intencion.DUDA => "🤔",
                    Intencion.PETICION => "🙏",
                    Intencion.DESPEDIDA => "👋",
                    _ => "💬"
                };
                Console.WriteLine($"🎯 Intención: {iconoIntencion} {resultado.Intencion} ({resultado.ConfianzaIntencion:P0} confianza)");

                if (resultado.EsPregunta)
                    Console.WriteLine("❓ Es una pregunta");

                if (resultado.EsUrgente)
                    Console.WriteLine("⚠️ URGENTE - requiere atención inmediata");
            }

            // Sentimiento
            string emojiSentimiento = resultado.Sentimiento switch
            {
                Sentimiento.MUY_POSITIVO => "😊",
                Sentimiento.POSITIVO => "🙂",
                Sentimiento.NEUTRAL => "😐",
                Sentimiento.NEGATIVO => "☹️",
                Sentimiento.MUY_NEGATIVO => "😠",
                _ => "😐"
            };
            Console.WriteLine($"😊 Sentimiento: {emojiSentimiento} {resultado.Sentimiento} (puntuación: {resultado.PuntuacionSentimiento:F2})");

            // Tema
            if (!string.IsNullOrEmpty(resultado.TemaPrincipal))
                Console.WriteLine($"📚 Tema: {resultado.TemaPrincipal}");

            // Palabras clave
            if (resultado.PalabrasClave.Any())
                Console.WriteLine($"🔑 Palabras clave: {string.Join(", ", resultado.PalabrasClave.Take(7))}");

            // Verbos (para frases)
            if (resultado.Verbos.Any() && resultado.TipoEntrada != TipoEntrada.DOCUMENTO_COMPLETO)
                Console.WriteLine($"🔧 Verbos: {string.Join(", ", resultado.Verbos)}");

            // Entidades
            if (resultado.Entidades.Any())
            {
                Console.WriteLine($"\n🏷️ Entidades encontradas:");
                foreach (var grupo in resultado.Entidades.GroupBy(e => e.Tipo).Take(5))
                {
                    Console.WriteLine($"  • {grupo.Key}: {grupo.Count()} encontradas");
                    foreach (var entidad in grupo.Take(3))
                    {
                        Console.WriteLine($"    - {entidad.Valor}");
                    }
                }
            }

            // Sugerencias (para frases)
            if (resultado.Sugerencias.Any())
            {
                Console.WriteLine($"\n💡 Sugerencias:");
                foreach (var sugerencia in resultado.Sugerencias)
                {
                    Console.WriteLine($"  • {sugerencia}");
                }
            }

            // Respuesta sugerida (para frases)
            if (!string.IsNullOrEmpty(resultado.RespuestaSugerida) && resultado.TipoEntrada != TipoEntrada.DOCUMENTO_COMPLETO)
            {
                Console.WriteLine($"\n🤖 Respuesta sugerida: \"{resultado.RespuestaSugerida}\"");
            }

            // Resumen
            if (!string.IsNullOrEmpty(resultado.ResumenAutomatico))
            {
                Console.WriteLine($"\n📋 Resumen: {resultado.ResumenAutomatico}");
            }
        }
    }
    }
#endregion
