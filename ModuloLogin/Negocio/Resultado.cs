namespace ModuloLogin.Negocio
{
    // Clase simple para devolver si una operacion salio bien o con que errores
    public class Resultado
    {
        public bool Exito { get; set; }
        public List<string> Errores { get; set; } = new List<string>();

        public static Resultado Ok()
        {
            return new Resultado { Exito = true };
        }

        public static Resultado Error(string mensaje)
        {
            var resultado = new Resultado { Exito = false };
            resultado.Errores.Add(mensaje);
            return resultado;
        }

        public static Resultado Error(IEnumerable<string> mensajes)
        {
            var resultado = new Resultado { Exito = false };
            resultado.Errores.AddRange(mensajes);
            return resultado;
        }
    }
}
