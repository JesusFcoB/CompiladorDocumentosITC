using compiladorDoc;
using GroupDocs.Parser; // Asegúrate de tener esta referencia para extraer texto de documentos  
using GroupDocs.Parser.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace compiladorDoc
{
    public class CompiladorUniversal
    {

        private readonly bool _modoDebug;

        // Expandidos para español
        private readonly HashSet<string> _stopWords = new HashSet<string>
        {
            "el", "la", "los", "las", "un", "una", "unos", "unas", "y", "e", "o", "u", "ni", "que",
            "de", "del", "a", "ante", "bajo", "con", "contra", "desde", "en", "entre", "hacia", "hasta",
            "mediante", "para", "por", "según", "sin", "so", "sobre", "tras", "durante", "mediante",
            "lo", "le", "les", "me", "te", "se", "nos", "os", "mi", "tu", "su", "este", "ese", "aquel",
            "esto", "eso", "aquello", "algún", "ningún", "todo", "cual", "cuales", "cuanto", "cuantos" // Más comunes en español
        };

        private readonly HashSet<string> _verbosComunes = new HashSet<string>
        {
            "ser", "estar", "haber", "tener", "hacer", "poder", "decir", "ir", "ver", "dar", "saber",
            "querer", "llegar", "pasar", "deber", "poner", "parecer", "quedar", "creer", "hablar",
            "llevar", "dejar", "seguir", "encontrar", "llamar", "venir", "pensar", "salir", "volver",
            "tomar", "conocer", "vivir", "sentir", "tratar", "mirar", "contar", "empezar", "esperar",
            "buscar", "necesitar", "comprar", "trabajar", "estudiar", "leer", "escribir", "aprender",
            "enseñar", "ayudar", "enviar", "recibir", "vender", "jugar", "comer", "beber", "dormir", // Más verbos
            "correr", "andar", "vivir", "morir", "nacer" // Conjugaciones básicas no incluidas, pero stemmer ayudará
        };

        private readonly HashSet<string> _palabrasUrgencia = new HashSet<string>
        {
            "urgente", "inmediato", "ya", "rápido", "pronto", "ahora mismo", "emergencia", "importante",
            "crítico", "asap", "urgencia", "prisa", "apresurado", "inaplazable", "prioridad" // Más en español
        };

        private readonly Dictionary<Intencion, Regex> _patronesIntencion = new Dictionary<Intencion, Regex>
        {
            { Intencion.SALUDO, new Regex(@"^(hola|buenos días|buenas tardes|buenas noches|hey|qué tal|saludos|buenas|qué pasa|buen día)", RegexOptions.IgnoreCase) },
            { Intencion.PREGUNTA, new Regex(@"^(qué|quién|cuándo|dónde|por qué|cómo|cuál|cuánto|me puedes decir|sabes|conoces|puedes explicar|dime|explícame)", RegexOptions.IgnoreCase) },
            { Intencion.ORDEN, new Regex(@"^(necesito|quiero|debes|tienes que|haz|busca|envía|manda|compra|llama|exijo|haga|hagan)", RegexOptions.IgnoreCase) },
            { Intencion.DUDA, new Regex(@"(no sé|no estoy seguro|tal vez|quizás|a lo mejor|dudo|incierto|probablemente|posiblemente)", RegexOptions.IgnoreCase) },
            { Intencion.QUEJA, new Regex(@"(mal|peor|terrible|horrible|queja|problema|error|fallo|no funciona|no sirve|fatal|desastre)", RegexOptions.IgnoreCase) },
            { Intencion.PETICION, new Regex(@"(podrías|puedes|ayúdame|necesito ayuda|me ayudas|por favor|te agradecería|si puedes|favor de)", RegexOptions.IgnoreCase) },
            { Intencion.DESPEDIDA, new Regex(@"^(adiós|chao|hasta luego|nos vemos|bye|hasta pronto|me voy|cuídate|saludos finales)", RegexOptions.IgnoreCase) },
            { Intencion.INFORMACION, new Regex(@"(información|info|datos|detalles|características|especificaciones|explica|describe)", RegexOptions.IgnoreCase) },
            // Nueva: AFIRMACION
            { Intencion.AFIRMACION, new Regex(@"(sí|claro|exacto|de acuerdo|correcto|afirmativo|estoy de acuerdo)", RegexOptions.IgnoreCase) }
        };

        public CompiladorUniversal(bool modoDebug = false)
        {
            _modoDebug = modoDebug;
        }

        // Método principal ampliado: soporta lista de entradas (archivos o textos)
        public List<AnalisisResult> Compilar(List<string> entradas)
        {
            var resultados = new List<AnalisisResult>();
            foreach (var entrada in entradas)
            {
                if (File.Exists(entrada))
                {
                    resultados.Add(CompilarDocumento(entrada));
                }
                else
                {
                    resultados.Add(CompilarFrase(entrada));
                }
            }
            return resultados;
        }

        public AnalisisResult CompilarDocumento(string filePath)
        {
            if (_modoDebug) Console.WriteLine("📄 Detectado: DOCUMENTO COMPLETO");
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
                MensajesIndividuales = mensajes.Select(m => CompilarFrase(m)).ToList()
            };
            // Análisis global ampliado
            var textoCompleto = string.Join(" ", mensajes);
            var analisisGlobal = ProcesarTexto(textoCompleto, TipoEntrada.CONVERSACION);
            resultado.TemaPrincipal = analisisGlobal.TemaPrincipal;
            resultado.PalabrasClave = analisisGlobal.PalabrasClave;
            resultado.Sentimiento = analisisGlobal.Sentimiento;
            resultado.Intencion = Intencion.INFORMACION;
            resultado.ResumenAutomatico = GenerarResumenConversacion(resultado.MensajesIndividuales);
            resultado.TonoConversacion = DeterminarTonoConversacion(resultado.MensajesIndividuales);
            // Nuevo: Participantes (asumiendo formato "Usuario: texto")
            resultado.ParticipacionPorUsuario = mensajes.GroupBy(m => m.Split(':').FirstOrDefault()?.Trim() ?? "Desconocido")
                .ToDictionary(g => g.Key, g => g.Count());
            resultado.TotalParticipantes = resultado.ParticipacionPorUsuario.Count;
            return resultado;
        }

        // Sobrecarga para una sola entrada (la más usada en consola)
        public AnalisisResult Compilar(string entrada)
        {
            if (string.IsNullOrWhiteSpace(entrada))
            {
                Console.WriteLine("Entrada vacía detectada.");
                return new AnalisisResult { TextoOriginal = "", ResumenAutomatico = "Sin contenido" };
            }

            entrada = entrada.Trim();

            if (File.Exists(entrada))
            {
                if (_modoDebug) Console.WriteLine($"→ Detectado como archivo: {entrada}");
                return CompilarDocumento(entrada);
            }
            else
            {
                if (_modoDebug) Console.WriteLine("→ Detectado como texto directo");
                return CompilarFrase(entrada);
            }
        }
        private AnalisisResult ProcesarTexto(string texto, TipoEntrada tipoEntrada)
        {
            var resultado = new AnalisisResult
            {
                TipoEntrada = tipoEntrada,
                TextoOriginal = texto
            };

            // FASE 1: Detección de idioma (simple, basada en stop words)
            resultado.IdiomaDetectado = DetectarIdioma(texto);

            // FASE 2: Análisis Léxico ampliado
            var tokens = Tokenizar(texto);
            resultado.NumeroTokens = tokens.Count;

            // FASE 3: Análisis Sintáctico
            var parrafos = AnalizarParrafos(tokens);
            resultado.NumeroParrafos = parrafos.Count;

            // FASE 4: Análisis Semántico Básico
            resultado.FrecuenciaPalabras = CalcularFrecuenciaPalabras(tokens);
            resultado.PalabrasClave = ExtraerPalabrasClave(resultado.FrecuenciaPalabras);
            resultado.Verbos = ExtraerVerbos(tokens);
            resultado.EsPregunta = DetectarSiEsPregunta(texto);
            resultado.EsUrgente = DetectarUrgencia(texto);

            // Nuevo: Stemming y TF-IDF
            var stems = AplicarStemming(resultado.PalabrasClave);
            resultado.TfIdfPalabras = CalcularTfIdf(resultado.FrecuenciaPalabras, new List<Dictionary<string, int>> { resultado.FrecuenciaPalabras }); // Simple para un doc

            // FASE 5: Detectar Intención
            var deteccionIntencion = DetectarIntencion(texto);
            resultado.Intencion = deteccionIntencion.Item1;
            resultado.ConfianzaIntencion = deteccionIntencion.Item2;

            // FASE 6: Análisis de Sentimiento ampliado
            var sentimiento = AnalizarSentimiento(texto);
            resultado.Sentimiento = sentimiento.Item1;
            resultado.PuntuacionSentimiento = sentimiento.Item2;

            // FASE 7: Extraer Entidades ampliadas
            resultado.Entidades = ExtraerEntidades(texto);
            resultado.ConteoEntidades = resultado.Entidades.GroupBy(e => e.Tipo).ToDictionary(g => g.Key, g => g.Count());

            // FASE 8: Determinar Tema
            resultado.TemaPrincipal = DeterminarTema(resultado.PalabrasClave, resultado.Verbos);

            // FASE 9: Clasificar
            var clasificacion = ClasificarEntrada(resultado);
            resultado.Clasificacion = clasificacion.Item1;
            resultado.ConfianzaClasificacion = clasificacion.Item2;

            // FASE 10: Generar Título
            resultado.Titulo = GenerarTitulo(resultado);

            // FASE 11: Generar Sugerencias y Respuesta
            resultado.Sugerencias = GenerarSugerencias(resultado);
            resultado.RespuestaSugerida = SugerirRespuesta(resultado);

            // FASE 12: Generar Resumen
            resultado.ResumenAutomatico = GenerarResumen(resultado);

            // Nuevo: Complejidad y Nube de palabras
            resultado.NivelComplejidad = CalcularComplejidad(texto);
            resultado.NubePalabras = GenerarNubePalabras(resultado.FrecuenciaPalabras);

            return resultado;
        }

        // === MÉTODOS AMPLIADOS ===

        private List<Token> Tokenizar(string texto)
        {
            var tokens = new List<Token>();
            // Regex ampliado para español: palabras con acentos, ñ, contracciones, emails, urls, números con decimales
            var regex = new Regex(@"[\wáéíóúñÁÉÍÓÚÑ]+(?:['-][\wáéíóúñÁÉÍÓÚÑ]+)?|https?://\S+|\b[\w\.-]+@[\w\.-]+\b|\d+(?:[.,]\d+)?|[¿¡\p{P}]");
            int pos = 0;
            foreach (Match m in regex.Matches(texto))
            {
                string valor = m.Value;
                string tipo = valor switch
                {
                    var v when Regex.IsMatch(v, @"^\d+(?:[.,]\d+)?$") => "NUMERO",
                    var v when v.Contains("@") && v.Contains(".") => "EMAIL",
                    var v when v.StartsWith("http") => "URL",
                    var v when Regex.IsMatch(v, @"^[¿¡\p{P}]$") => "SIGNO",
                    _ => "PALABRA"
                };
                tokens.Add(new Token { Tipo = tipo, Valor = valor, Posicion = m.Index });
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
                if (token.Valor == "." || token.Valor == "!" || token.Valor == "?" || token.Valor == "\n" || token.Valor == "\r")
                {
                    if (parrafoActual.Tokens.Count > 1)
                    {
                        parrafos.Add(parrafoActual);
                        parrafoActual = new Parrafo { NumeroLinea = parrafos.Count + 1 };
                    }
                }
            }
            if (parrafoActual.Tokens.Any()) parrafos.Add(parrafoActual);
            return parrafos;
        }

        private Dictionary<string, int> CalcularFrecuenciaPalabras(List<Token> tokens)
        {
            var frecuencias = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var token in tokens.Where(t => t.Tipo == "PALABRA"))
            {
                string palabra = token.Valor.ToLower();
                if (palabra.Length > 2 && !_stopWords.Contains(palabra))
                {
                    frecuencias[palabra] = frecuencias.GetValueOrDefault(palabra) + 1;
                }
            }
            return frecuencias;
        }

        private List<string> ExtraerPalabrasClave(Dictionary<string, int> frecuencias, int cantidad = 10)
        {
            return frecuencias.OrderByDescending(kvp => kvp.Value).Take(cantidad).Select(kvp => kvp.Key).ToList();
        }

        private List<string> ExtraerVerbos(List<Token> tokens)
        {
            return tokens.Where(t => t.Tipo == "PALABRA" && _verbosComunes.Contains(t.Valor.ToLower()))
                         .Select(t => t.Valor.ToLower()).Distinct().ToList();
        }

        private bool DetectarSiEsPregunta(string texto)
        {
            return texto.TrimEnd().EndsWith("?") || texto.StartsWith("¿") ||
                   Regex.IsMatch(texto.ToLower(), @"^(qué|quién|cuándo|dónde|por qué|cómo|cuál|cuánto)");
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
                    double puntuacion = 1.0 + (match.Length > 5 ? 0.2 : 0) + (match.Index == 0 ? 0.3 : 0);
                    if (puntuacion > maxPuntuacion)
                    {
                        maxPuntuacion = puntuacion;
                        intencionDetectada = patron.Key;
                    }
                }
            }
            if (texto.TrimEnd().EndsWith("?") && maxPuntuacion < 0.5)
                return Tuple.Create(Intencion.PREGUNTA, 0.7);
            return Tuple.Create(intencionDetectada, maxPuntuacion / 1.5); // Normalizado
        }

        private Tuple<Sentimiento, double> AnalizarSentimiento(string texto)
        {
            var palabrasPositivas = new Dictionary<string, double>
            {
                {"bueno", 0.8}, {"excelente", 1.0}, {"genial", 0.9}, {"fantástico", 1.0}, {"feliz", 0.8},
                {"contento", 0.7}, {"alegre", 0.7}, {"mejor", 0.6}, {"gracias", 0.8}, {"perfecto", 1.0},
                {"maravilloso", 1.0}, {"increíble", 0.9}, {"estupendo", 0.9}, {"magnífico", 1.0}, {"positivo", 0.7} // Más
            };
            var palabrasNegativas = new Dictionary<string, double>
            {
                {"mal", -0.7}, {"malo", -0.8}, {"terrible", -1.0}, {"horrible", -1.0}, {"triste", -0.8},
                {"enojado", -0.8}, {"problema", -0.6}, {"error", -0.6}, {"peor", -0.9}, {"odio", -1.0},
                {"queja", -0.6}, {"fallo", -0.7}, {"desastre", -1.0}, {"fatal", -0.9}, {"negativo", -0.7} // Más
            };
            var negadores = new HashSet<string> { "no", "nunca", "jamás", "ni", "tampoco" };

            double puntuacion = 0;
            int contador = 0;
            var palabras = texto.ToLower().Split(' ');
            for (int i = 0; i < palabras.Length; i++)
            {
                string palabra = palabras[i];
                double valor = 0;
                if (palabrasPositivas.TryGetValue(palabra, out double pos)) valor = pos;
                else if (palabrasNegativas.TryGetValue(palabra, out double neg)) valor = neg;

                if (valor != 0)
                {
                    // Manejo de negación: si hay negador antes, invertir
                    if (i > 0 && negadores.Contains(palabras[i - 1]))
                        valor = -valor;
                    puntuacion += valor;
                    contador++;
                }
            }

            if (contador == 0) return Tuple.Create(Sentimiento.NEUTRAL, 0.0);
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
            var patrones = new Dictionary<string, Regex>
            {
                {"EMAIL", new Regex(@"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b")},
                {"URL", new Regex(@"https?:\/\/[^\s]+|www\.[^\s]+")},
                {"TELEFONO", new Regex(@"\+?\d{1,4}?[-.\s]?\(?\d{1,3}?\)?[-.\s]?\d{1,4}[-.\s]?\d{1,4}[-.\s]?\d{1,9}")},
                {"FECHA", new Regex(@"\b\d{1,2}[/-]\d{1,2}[/-]\d{2,4}\b|\b\d{1,2}\s+(?:enero|febrero|marzo|abril|mayo|junio|julio|agosto|septiembre|octubre|noviembre|diciembre)\s+\d{4}\b")},
                {"MONEDA", new Regex(@"\$\s?\d+(?:\.\d{2})?|\d+\s?(?:dólares|euros|pesos|€|USD|EUR|MXN)")},
                {"HORA", new Regex(@"\b\d{1,2}:\d{2}\s?(?:AM|PM|am|pm)?\b")},
                {"HASHTAG", new Regex(@"#\w+")},
                {"MENCION", new Regex(@"@\w+")},
                // Nuevas para México/Español
                {"RFC", new Regex(@"\b[A-Z]{3,4}\d{6}[A-Z0-9]{3}\b")}, // RFC mexicano
                {"CURP", new Regex(@"\b[A-Z]{4}\d{6}[HM][A-Z]{5}[A-Z\d]{2}\b")}, // CURP
                {"CP", new Regex(@"\b\d{5}\b")}, // Código Postal (simple)
                {"PLACA_MX", new Regex(@"\b[A-Z]{3}-\d{3}-[A-Z]?\b|\b\d{3}-[A-Z]{3}\b")} // Placas vehículos MX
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
            if (!palabrasClave.Any() && !verbos.Any()) return "indeterminado";
            var combinacion = verbos.Take(3).Concat(palabrasClave.Take(5)).ToList();
            return string.Join(" ", combinacion);
        }

        private Tuple<TipoDocumento, double> ClasificarEntrada(AnalisisResult resultado)
        {
            var palabrasTipo = new Dictionary<TipoDocumento, HashSet<string>>
            {
                {TipoDocumento.CONTRATO, new HashSet<string> {"cláusula", "contrato", "partes", "acuerdo", "firma", "testigo", "notario"}},
                {TipoDocumento.FACTURA, new HashSet<string> {"factura", "total", "iva", "importe", "cliente", "proveedor", "cfdi"}},
                {TipoDocumento.NOTICIA, new HashSet<string> {"noticia", "periódico", "fuentes", "según", "informó", "reportero"}},
                {TipoDocumento.INFORME, new HashSet<string> {"informe", "análisis", "resultados", "conclusión", "recomendaciones"}},
                {TipoDocumento.CORREO, new HashSet<string> {"estimado", "saludos", "adjunto", "recibido", "asunto"}},
                {TipoDocumento.CURRICULUM, new HashSet<string> {"experiencia", "formación", "educación", "habilidades", "cv"}},
                // Nuevos
                {TipoDocumento.LEGAL_MX, new HashSet<string> {"ley", "artículo", "código", "juicio", "demanda", "sat", "imss"}},
                {TipoDocumento.CHAT, new HashSet<string> {"hola", "bye", "ok", "jaja", "lol", "whatsapp"}}
            };

            double maxPuntuacion = 0;
            TipoDocumento mejorClasificacion = TipoDocumento.DESCONOCIDO;
            foreach (var tipo in palabrasTipo)
            {
                double puntuacion = resultado.PalabrasClave.Count(p => tipo.Value.Contains(p.ToLower())) * 2;
                puntuacion += resultado.Entidades.Count(e => tipo.Value.Contains(e.Valor.ToLower()));
                if (puntuacion > maxPuntuacion)
                {
                    maxPuntuacion = puntuacion;
                    mejorClasificacion = tipo.Key;
                }
            }
            double confianza = maxPuntuacion > 0 ? Math.Min(1.0, maxPuntuacion / 10.0) : 0;
            return Tuple.Create(mejorClasificacion, confianza);
        }

        private string GenerarTitulo(AnalisisResult resultado)
        {
            if (resultado.TipoEntrada == TipoEntrada.FRASE_SIMPLE)
                return resultado.TextoOriginal.Length > 50 ? resultado.TextoOriginal.Substring(0, 47) + "..." : resultado.TextoOriginal;

            var oraciones = Regex.Split(resultado.TextoOriginal, @"[.!?]");
            if (oraciones.Any())
            {
                string primera = oraciones[0].Trim();
                if (!string.IsNullOrEmpty(primera))
                    return primera.Length > 50 ? primera.Substring(0, 47) + "..." : primera;
            }
            return string.Join(" ", resultado.PalabrasClave.Take(5)).ToUpper();
        }

        private List<string> GenerarSugerencias(AnalisisResult resultado)
        {
            var sugerencias = new List<string>();
            if (resultado.EsUrgente) sugerencias.Add("⚠️ Priorizar: Esto parece urgente.");
            switch (resultado.Intencion)
            {
                case Intencion.PREGUNTA: sugerencias.AddRange(new[] { "¿Más detalles?", "Puedo investigar más." }); break;
                case Intencion.ORDEN: sugerencias.Add("Procesando solicitud..."); break;
                case Intencion.QUEJA: sugerencias.Add("Lamento el problema. ¿Cómo ayudar?"); break;
                case Intencion.SALUDO: sugerencias.Add("¿En qué ayudo hoy?"); break;
                case Intencion.DUDA: sugerencias.Add("Aclaremos eso juntos."); break;
                case Intencion.AFIRMACION: sugerencias.Add("Entendido, continuemos."); break;
            }
            if (resultado.Verbos.Contains("comprar")) sugerencias.Add("¿Ver opciones de compra?");
            return sugerencias.Distinct().ToList();
        }

        private string SugerirRespuesta(AnalisisResult resultado)
        {
            if (resultado.ConfianzaIntencion < 0.5) return "¿Puedes aclarar?";
            return resultado.Intencion switch
            {
                Intencion.SALUDO => "¡Hola! ¿Cómo va?",
                Intencion.PREGUNTA => "Buena pregunta, déjame ver...",
                Intencion.ORDEN => "De inmediato.",
                Intencion.QUEJA => "Lo siento, resolvámoslo.",
                Intencion.PETICION => "Con gusto ayudo.",
                Intencion.DUDA => "Entiendo, aclaremos.",
                Intencion.DESPEDIDA => "¡Hasta pronto!",
                Intencion.AFIRMACION => "Perfecto, sigamos.",
                _ => "Entendido."
            };
        }

        private string GenerarResumen(AnalisisResult resultado)
        {
            var partes = new List<string>();
            if (resultado.PalabrasClave.Any()) partes.Add($"Tema: {string.Join(", ", resultado.PalabrasClave.Take(3))}.");
            partes.Add($"Párrafos: {resultado.NumeroParrafos}.");
            if (resultado.Entidades.Any()) partes.Add($"Entidades: {string.Join(", ", resultado.ConteoEntidades.Keys)}.");
            partes.Add($"Complejidad: {resultado.NivelComplejidad:F1} (fácil si >60).");
            return string.Join(" ", partes);
        }

        private string GenerarResumenConversacion(List<AnalisisResult> mensajes)
        {
            int preguntas = mensajes.Count(m => m.EsPregunta);
            int urgentes = mensajes.Count(m => m.EsUrgente);
            return $"Conversación de {mensajes.Count} msgs. {preguntas} preguntas, {urgentes} urgentes. Tono: {DeterminarTonoConversacion(mensajes)}.";
        }

        private string DeterminarTonoConversacion(List<AnalisisResult> mensajes)
        {
            if (mensajes.Any(m => m.EsUrgente)) return "urgente";
            if (mensajes.Count(m => m.EsPregunta) > mensajes.Count * 0.5) return "inquisitivo";
            if (mensajes.Count(m => m.Intencion == Intencion.ORDEN) > mensajes.Count * 0.3) return "directivo";
            if (mensajes.Average(m => m.PuntuacionSentimiento) > 0.2) return "positivo";
            return "informal";
        }

        private string ExtraerTexto(string filePath)
        {
            if (!File.Exists(filePath)) return "ERROR: Archivo no encontrado.";
            using (Parser parser = new Parser(filePath))
            {
                if (parser.Features.Text)
                {
                    using (TextReader reader = parser.GetText())
                    {
                        string texto = reader?.ReadToEnd() ?? "Sin texto.";
                        return LimpiarMetadatos(texto);
                    }
                }
            }
            return "Archivo no legible.";
        }

        private string LimpiarMetadatos(string texto)
        {
            var metadatos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "evaluation", "only", "created", "microsoft", "word", "office", "assessment", "test", "demo",
                "trial", "version", "document", "property", "metadata", "author", "company", "last modified",
                "created by", "modified by", "revision", "page", "section", "confidential" // Más
            };
            var lineas = texto.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                              .Where(l => !string.IsNullOrWhiteSpace(l) && l.Length > 3)
                              .Where(l => l.Split(' ').Any(w => !metadatos.Contains(w.Trim('.', ',', ';', ':').ToLower())))
                              .ToList();
            return string.Join(" ", lineas);
        }

        // === NUEVOS MÉTODOS ===

        private string DetectarIdioma(string texto)
        {
            // Simple: cuenta stop words en español
            int countEspanol = _stopWords.Count(sw => texto.ToLower().Contains(sw));
            return countEspanol > 5 ? "Español" : "Desconocido";
        }

        private List<string> AplicarStemming(List<string> palabras)
        {
            // Stemmer simple para español (reglas básicas, no usa lib externa)
            var stems = new List<string>();
            foreach (var p in palabras)
            {
                string stem = p.ToLower();
                if (stem.EndsWith("ando") || stem.EndsWith("iendo")) stem = stem.Substring(0, stem.Length - 4);
                else if (stem.EndsWith("ar") || stem.EndsWith("er") || stem.EndsWith("ir")) stem = stem.Substring(0, stem.Length - 2);
                else if (stem.EndsWith("es")) stem = stem.Substring(0, stem.Length - 2);
                else if (stem.EndsWith("s")) stem = stem.Substring(0, stem.Length - 1);
                stems.Add(stem);
            }
            return stems.Distinct().ToList();
        }

        private Dictionary<string, double> CalcularTfIdf(Dictionary<string, int> freq, List<Dictionary<string, int>> allDocs)
        {
            var tfidf = new Dictionary<string, double>();
            int numDocs = allDocs.Count;
            foreach (var kvp in freq)
            {
                double tf = (double)kvp.Value / freq.Values.Sum();
                int df = allDocs.Count(d => d.ContainsKey(kvp.Key));
                double idf = Math.Log((double)numDocs / (df + 1));
                tfidf[kvp.Key] = tf * idf;
            }
            return tfidf;
        }

        private double CalcularComplejidad(string texto)
        {
            // Fórmula Fernández Huerta para español: 206.84 - (0.60 * silabas_por_palabra) - (1.02 * palabras_por_oracion)
            var palabras = texto.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
            var oraciones = Regex.Matches(texto, @"[.!?]").Count + 1;
            var silabas = texto.Count(c => "aeiouáéíóú".Contains(c)) + (texto.Count(c => "y".Contains(c)) / 2); // Aprox
            double spp = (double)silabas / palabras;
            double ppo = (double)palabras / oraciones;
            return 206.84 - (0.60 * spp) - (1.02 * ppo);
        }

        private string GenerarNubePalabras(Dictionary<string, int> freq)
        {
            // Representación textual: palabra:tamaño (basado en freq)
            return string.Join(", ", freq.OrderByDescending(k => k.Value).Take(10).Select(k => $"{k.Key}:{k.Value * 10}pt"));
        }

        // Método nuevo: Exportar a JSON
        public void ExportarResultado(AnalisisResult resultado, string path)
        {
            string json = JsonSerializer.Serialize(resultado, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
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
