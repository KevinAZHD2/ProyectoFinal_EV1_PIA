using Shared.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using MySql.Data.MySqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using System;

namespace Backend.API.Repositories
{
    public class AnimeSqlRepository : IRepository<Anime>
    {
        private string connectionString;

        public AnimeSqlRepository(IConfiguration configuration)
        {
            this.connectionString = configuration.GetConnectionString("MySqlConnection");
        }

        private MySqlConnection GetConnection()
        {
            return new MySqlConnection(this.connectionString);
        }

        public async Task<List<Anime>> GetAllAsync()
        {
            var lista = new List<Anime>();
            using (var conexion = GetConnection())
            {
                await conexion.OpenAsync();
                var comando = new MySqlCommand("SELECT * FROM Animes", conexion);
                using (var lector = await comando.ExecuteReaderAsync())
                {
                    while (await lector.ReadAsync())
                    {
                        lista.Add(MapReaderToAnime(lector));
                    }
                }
            }
            return lista;
        }

        public async Task<Anime> GetByIdAsync(int id)
        {
            Anime animeEncontrado = null;
            using (var conexion = GetConnection())
            {
                await conexion.OpenAsync();
                var comando = new MySqlCommand("SELECT * FROM Animes WHERE MyAnimeListId = @id", conexion);
                comando.Parameters.AddWithValue("@id", id);
                using (var lector = await comando.ExecuteReaderAsync())
                {
                    if (await lector.ReadAsync())
                    {
                        animeEncontrado = MapReaderToAnime(lector);
                    }
                }
            }
            return animeEncontrado;
        }

        public async Task AddAsync(Anime entidad)
        {
            using (var conexion = GetConnection())
            {
                await conexion.OpenAsync();

                var query = @"INSERT INTO Animes (
                                MyAnimeListId, Title, Description, ImageUrl, Type, Episodes, Score, Popularity, ReleasedYear,
                                Status, Premiered, Genres, Studios
                              ) 
                              VALUES (
                                @Id, @Title, @Desc, @Img, @Type, @Ep, @Score, @Pop, @Year,
                                @Status, @Premiered, @Genres, @Studios
                              )";

                var comando = new MySqlCommand(query, conexion);

                comando.Parameters.AddWithValue("@Id", entidad.MyAnimeListId);
                comando.Parameters.AddWithValue("@Title", entidad.Title ?? "");
                comando.Parameters.AddWithValue("@Desc", entidad.Description ?? "");
                comando.Parameters.AddWithValue("@Img", entidad.ImageUrl ?? "");
                comando.Parameters.AddWithValue("@Type", entidad.Type ?? "");
                comando.Parameters.AddWithValue("@Ep", entidad.Episodes ?? 0);
                comando.Parameters.AddWithValue("@Score", entidad.Score ?? 0);
                comando.Parameters.AddWithValue("@Pop", entidad.Popularity ?? 0);
                comando.Parameters.AddWithValue("@Year", entidad.ReleasedYear ?? 0);
                comando.Parameters.AddWithValue("@Status", entidad.Status ?? "");
                comando.Parameters.AddWithValue("@Premiered", entidad.Premiered ?? "");
                comando.Parameters.AddWithValue("@Genres", entidad.Genres ?? "");
                comando.Parameters.AddWithValue("@Studios", entidad.Studios ?? "");

                await comando.ExecuteNonQueryAsync();
            }
        }

        public async Task DeleteAsync(int id)
        {
            using (var conexion = GetConnection())
            {
                await conexion.OpenAsync();
                var comando = new MySqlCommand("DELETE FROM Animes WHERE MyAnimeListId = @id", conexion);
                comando.Parameters.AddWithValue("@id", id);
                await comando.ExecuteNonQueryAsync();
            }
        }
        public async Task UpdateAsync(Anime entidad)
        {
            using (var conexion = GetConnection())
            {
                await conexion.OpenAsync();

                var query = @"UPDATE Animes SET 
                        Title = @Title, 
                        Description = @Desc,
                        ImageUrl = @Img,
                        Type = @Type,
                        Episodes = @Ep,
                        Status = @Status,
                        Premiered = @Premiered,
                        ReleasedYear = @Year,
                        Genres = @Genres,
                        Studios = @Studios,
                        Score = @Score,
                        Popularity = @Pop
                      WHERE MyAnimeListId = @Id";

                var comando = new MySqlCommand(query, conexion);

                comando.Parameters.AddWithValue("@Id", entidad.MyAnimeListId);
                comando.Parameters.AddWithValue("@Title", entidad.Title ?? "");
                comando.Parameters.AddWithValue("@Desc", entidad.Description ?? "");
                comando.Parameters.AddWithValue("@Img", entidad.ImageUrl ?? "");
                comando.Parameters.AddWithValue("@Type", entidad.Type ?? "");
                comando.Parameters.AddWithValue("@Ep", entidad.Episodes ?? 0);
                comando.Parameters.AddWithValue("@Score", entidad.Score ?? 0);
                comando.Parameters.AddWithValue("@Pop", entidad.Popularity ?? 0);
                comando.Parameters.AddWithValue("@Year", entidad.ReleasedYear ?? 0);
                comando.Parameters.AddWithValue("@Status", entidad.Status ?? "");
                comando.Parameters.AddWithValue("@Premiered", entidad.Premiered ?? "");
                comando.Parameters.AddWithValue("@Genres", entidad.Genres ?? "");
                comando.Parameters.AddWithValue("@Studios", entidad.Studios ?? "");

                await comando.ExecuteNonQueryAsync();
            }
        }

        public async Task LoadDataAsync(string rutaArchivo)
        {
            await Task.CompletedTask;
        }

        public string GetStorageType() => "MySQL Database";

        private Anime MapReaderToAnime(IDataReader lector)
        {
            var anime = new Anime();

            anime.MyAnimeListId = Convert.ToInt32(lector["MyAnimeListId"]);

            anime.Title = lector["Title"] == DBNull.Value ? null : lector["Title"].ToString();
            anime.Description = lector["Description"] == DBNull.Value ? null : lector["Description"].ToString();
            anime.ImageUrl = lector["ImageUrl"] == DBNull.Value ? null : lector["ImageUrl"].ToString();
            anime.Type = lector["Type"] == DBNull.Value ? null : lector["Type"].ToString();
            anime.Status = lector["Status"] == DBNull.Value ? null : lector["Status"].ToString();
            anime.Premiered = lector["Premiered"] == DBNull.Value ? null : lector["Premiered"].ToString();
            anime.Genres = lector["Genres"] == DBNull.Value ? null : lector["Genres"].ToString();
            anime.Studios = lector["Studios"] == DBNull.Value ? null : lector["Studios"].ToString();

            if (lector["Episodes"] != DBNull.Value)
                anime.Episodes = Convert.ToDouble(lector["Episodes"]);

            if (lector["Score"] != DBNull.Value)
                anime.Score = Convert.ToDouble(lector["Score"]);

            if (lector["Popularity"] != DBNull.Value)
                anime.Popularity = Convert.ToInt32(lector["Popularity"]);

            if (lector["ReleasedYear"] != DBNull.Value)
                anime.ReleasedYear = Convert.ToDouble(lector["ReleasedYear"]);

            return anime;
        }
    }
}