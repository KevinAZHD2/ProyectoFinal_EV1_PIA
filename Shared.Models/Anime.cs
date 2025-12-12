namespace Shared.Models
{
    //Clase Anime que representa un anime
    public class Anime
    {
        public int MyAnimeListId { get; set; } //ID
        public string Title { get; set; } //Título
        public string Description { get; set; } //Descripción
        public string ImageUrl { get; set; } //URL de la imagen
        public string Type { get; set; } //Tipo
        public double? Episodes { get; set; } //Episodios
        public string Status { get; set; } //Estado
        public string Premiered { get; set; } //Temporada y año de estreno
        public double? ReleasedYear { get; set; } //Año de lanzamiento
        public string Genres { get; set; } //Géneros
        public string Studios { get; set; } //Estudios de animación
        public double? Score { get; set; } //Calificación
        public int? Popularity { get; set; } //Popularidad

        //Constructor
        public Anime() { }
    }
}