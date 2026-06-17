using BnakFlux;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Bson.Serialization.Attributes;
using BnakFlux.Models;
using System.Runtime.InteropServices;

var connection = new MongoContext();
var ping = connection.Db.RunCommand<BsonDocument>(new BsonDocument("ping", 1));
Console.WriteLine($" Connection test : {ping}");
// Atelier 3.2
var nbClient = await connection.Customers.CountDocumentsAsync(_ => true);
var nbCompte = await connection.Accounts.CountDocumentsAsync(_ => true);

Console.WriteLine($" Client = { nbClient}, Compte = {nbCompte} ");

var client = await connection.Customers.Find(c => c.Email == "claire@bankflux.fr").FirstAsync();
Console.WriteLine($" Nom = {client.FullName}, City = {nbCompte} id = {client.Id} ");

// Atelier 3.3

var newClient = new Customer { FullName = "Claire ", Email = "claire@bankflux.fr", City = "Nantes" };
try
{
    await connection.Customers.InsertOneAsync(newClient);
}catch( MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
{
    Console.WriteLine($"L'email {newClient.Email} est dupliqué");

}

// read 
var f = Builders<Account>.Filter;
var claire = await connection.Customers.Find(c => c.Email == "claire@bankflux.fr").FirstAsync();
// compte de claire
var comptesClaire = await connection.Accounts.Find(f.Eq(a => a.CustomerId, claire.Id)).ToListAsync();
Console.WriteLine($"Comptes de {claire.FullName} : {comptesClaire.Count}");

// compte > 1000
var riches = await connection.Accounts.Find(f.Gt(a => a.Balance, 1000m)).ToListAsync();
Console.WriteLine($"Comptes > 1000 € : {riches.Count}");


// c) Comptes épargne ET solde > 5000 (And)
var epargneSolide = await connection.Accounts
    .Find(f.And(f.Eq(a => a.Type, "savings"), f.Gt(a => a.Balance, 5000m)))
    .ToListAsync();
Console.WriteLine($"Épargne > 5000 € : {epargneSolide.Count}");

var top = await connection.Accounts.Find(f.Empty)
    .Project(a => new { a.AccountNumber, a.Balance })
    .SortByDescending(a => a.Balance)
    .Limit(5)
    .ToListAsync();

Console.WriteLine("--- Top 5 soldes ---");

foreach (var a in top)
    Console.WriteLine($"  {a.AccountNumber} : {a.Balance} €");


// update and delete

var u = Builders<Account>.Update;

var depot = await connection.Accounts.UpdateOneAsync(
      a => a.AccountNumber == "FR76-3000-1007-9412-0001",
       u.Inc(a => a.Balance, 200m));
Console.WriteLine($"Comptes crédités : {depot.ModifiedCount}");


// mettre a jour une ville
await connection.Customers.UpdateOneAsync(
         c => c.Email == "claire@bankflux.fr",
         Builders<Customer>.Update.Set(c => c.City, "Villeurbanne"));

// Crediter 10 point 
await connection.Customers.UpdateOneAsync(
         c => c.Email == "claire@bankflux.fr",
          Builders<Customer>.Update.Inc(c => c.LoyaltyPoints, 10));

// activer un compte 
var active = await connection.Accounts.FindOneAndUpdateAsync<Account>(
                a => a.Status == "pending",
                u.Set(a => a.Status, "active"),
                 new FindOneAndUpdateOptions<Account> { ReturnDocument = ReturnDocument.After });
if (active is not null)
    Console.WriteLine($"Compte activé : {active.AccountNumber} → {active.Status}");

// Closture suppression
var suppr = await connection.Accounts.DeleteOneAsync(a => a.AccountNumber == "FR76-3000-1007-9412-0008");
Console.WriteLine($"Comptes supprimés : {suppr.DeletedCount}");