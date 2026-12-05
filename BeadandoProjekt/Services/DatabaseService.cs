using BeadandoProjekt.Models;
using SQLite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BeadandoProjekt.Services
{
    public class DatabaseService
    {
        private SQLiteAsyncConnection? _db;

        public async Task Init()
        {
            if (_db != null)
                return;

            // Az adatbázis fájl útvonalának lekérése a telefonon
            var databasePath = Path.Combine(FileSystem.AppDataDirectory, "TripTrackerData.db");

            _db = new SQLiteAsyncConnection(databasePath);

            // Táblák létrehozása a Model osztályaink alapján
            await _db.CreateTableAsync<Trip>();
            await _db.CreateTableAsync<TripPoint>();
            await _db.CreateTableAsync<Refueling>();
        }

        // --- UTAZÁS FUNKCIÓK ---

        public async Task<int> SaveTripAsync(Trip trip)
        {
            await Init();
            if (trip.Id != 0)
                return await _db!.UpdateAsync(trip); // Frissítés
            else
                return await _db!.InsertAsync(trip); // Új beszúrása
        }

        public async Task<int> SaveTripPointAsync(TripPoint tripPoint)
        {
            await Init();
            return await _db!.InsertAsync(tripPoint);
        }

        public async Task<List<Trip>> GetTripsAsync()
        {
            await Init();
            return await _db!.Table<Trip>().OrderByDescending(t => t.StartTime).ToListAsync();
        }
        public async Task<int> DeleteTripAsync(Trip trip)
        {
            return await _db.DeleteAsync(trip);
        }

        // --- TANKOLÁS FUNKCIÓK ---

        public async Task<int> SaveRefuelingAsync(Refueling refuel)
        {
            await Init();
            if (refuel.Id != 0)
                return await _db!.UpdateAsync(refuel);
            else
                return await _db!.InsertAsync(refuel);
        }

        public async Task<List<Refueling>> GetRefuelingsAsync()
        {
            await Init();
            // Lekérjük az összes tankolást dátum szerint csökkenő sorrendben
            return await _db!.Table<Refueling>().OrderByDescending(r => r.Date).ToListAsync();
        }

        public async Task<int> DeleteRefuelingAsync(Refueling refuel)
        {
            await Init();
            return await _db!.DeleteAsync(refuel);
        }
        public async Task<List<TripPoint>> GetTripPointsAsync(int tripId)
        {
            await Init();
            // Lekérjük az összes pontot, ami ehhez az utazáshoz tartozik, időrendben
            return await _db!.Table<TripPoint>()
                             .Where(p => p.TripId == tripId)
                             .OrderBy(p => p.Timestamp)
                             .ToListAsync();
        }
        public Task<int> UpdateRefuelingAsync(Refueling item) => _db.UpdateAsync(item);
    }
}
