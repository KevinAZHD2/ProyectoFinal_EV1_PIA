using System.Collections.Generic;
using System.Threading.Tasks;

namespace Shared.Models
{
    //Interfaz que define las operaciones CRUD
    public interface IRepository<T>
    {
        // Carga inicial desde el CSV
        Task LoadDataAsync(string filePath);

        // Operaciones CRUD requeridas
        Task<List<T>> GetAllAsync(); // Leer todo
        Task<T> GetByIdAsync(int id); // Leer uno
        Task AddAsync(T entity);      // Crear
        Task UpdateAsync(T entity);   // Actualizar
        Task DeleteAsync(int id);     // Borrar

        // Método extra para saber si estamos en Memoria o BBDD
        string GetStorageType();
    }
}