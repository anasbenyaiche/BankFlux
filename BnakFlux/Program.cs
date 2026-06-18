using BnakFlux;
using BnakFlux.Models;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using MongoDB.Driver.GeoJsonObjectModel;
using SharpCompress.Common.GZip;
using System.Collections.Generic;
using System.Runtime.InteropServices;



var ctx = new MongoContext();

Ping(ctx);
await LireAsync(ctx);
await CreerEtLireAsync(ctx);
await ModifierEtSupprimerAsync(ctx);
await LireReferenceAsync(ctx);
await TesterValidationAsync(ctx);
await DeposerAsync(ctx);
await CreerIndexAsync(ctx);
await ExpliquerAsync(ctx);
// ───────────────────────────────────────────────────────────────
//  Atelier 3.1 — Ping
// ───────────────────────────────────────────────────────────────
void Ping(MongoContext ctx)
{
    var pong = ctx.Db.RunCommand<BsonDocument>(new BsonDocument("ping", 1));
    Console.WriteLine($"Connexion OK : {pong}");
}

// ───────────────────────────────────────────────────────────────
//  Atelier 3.2 — Lecture et mapping POCO
// ───────────────────────────────────────────────────────────────
async Task LireAsync(MongoContext ctx)
{
    var nbClients = await ctx.Customers.CountDocumentsAsync(FilterDefinition<Customer>.Empty);
    var nbComptes = await ctx.Accounts.CountDocumentsAsync(FilterDefinition<Account>.Empty);
    Console.WriteLine($"Clients : {nbClients} — Comptes : {nbComptes}");

    var claire = await ctx.Customers.Find(c => c.Email == "claire@bankflux.fr").FirstAsync();
    Console.WriteLine($"{claire.FullName} ({claire.City}) — Id = {claire.Id}");
}

// ───────────────────────────────────────────────────────────────
//  Atelier 3.3 — CRUD : créer et lire
// ───────────────────────────────────────────────────────────────
async Task CreerEtLireAsync(MongoContext ctx)
{
    var nouveau = new Customer { FullName = "Léa Martin", Email = "lea@bankflux.fr", City = "Nantes" };
    try
    {
        await ctx.Customers.InsertOneAsync(nouveau);
        Console.WriteLine($"Client créé — Id : {nouveau.Id}");
    }
    catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
    {
        Console.WriteLine($"L'e-mail {nouveau.Email} existe déjà.");
        nouveau = await ctx.Customers.Find(c => c.Email == "lea@bankflux.fr").FirstAsync();
    }

    var dejaLa = await ctx.Accounts.Find(a => a.AccountNumber == "FR76-3000-1007-9412-0008").AnyAsync();
    if (!dejaLa)
    {
        await ctx.Accounts.InsertOneAsync(new Account
        {
            CustomerId = nouveau.Id!,
            AccountNumber = "FR76-3000-1007-9412-0008",
            Type = "checking",
            Balance = 500.00m
        });
    }

    var f = Builders<Account>.Filter;
    var claire = await ctx.Customers.Find(c => c.Email == "claire@bankflux.fr").FirstAsync();

    var comptesClaire = await ctx.Accounts.Find(f.Eq(a => a.CustomerId, claire.Id)).ToListAsync();
    Console.WriteLine($"Comptes de {claire.FullName} : {comptesClaire.Count}");

    var riches = await ctx.Accounts.Find(f.Gt(a => a.Balance, 1000m)).ToListAsync();
    Console.WriteLine($"Comptes > 1000 € : {riches.Count}");

    var epargneSolide = await ctx.Accounts
        .Find(f.And(f.Eq(a => a.Type, "savings"), f.Gt(a => a.Balance, 5000m)))
        .ToListAsync();
    Console.WriteLine($"Épargne > 5000 € : {epargneSolide.Count}");

    var top = await ctx.Accounts.Find(f.Empty)
        .Project(a => new { a.AccountNumber, a.Balance })
        .SortByDescending(a => a.Balance)
        .Limit(5)
        .ToListAsync();

    Console.WriteLine("--- Top 5 soldes ---");
    foreach (var a in top)
        Console.WriteLine($"  {a.AccountNumber} : {a.Balance} €");
}

// ───────────────────────────────────────────────────────────────
//  Atelier 3.4 — CRUD : mettre à jour et supprimer
// ───────────────────────────────────────────────────────────────
async Task ModifierEtSupprimerAsync(MongoContext ctx)
{
    var u = Builders<Account>.Update;

    var depot = await ctx.Accounts.UpdateOneAsync(
        a => a.AccountNumber == "FR76-3000-1007-9412-0001",
        u.Inc(a => a.Balance, 200m));
    Console.WriteLine($"Comptes crédités : {depot.ModifiedCount}");

    await ctx.Customers.UpdateOneAsync(
        c => c.Email == "claire@bankflux.fr",
        Builders<Customer>.Update.Set(c => c.City, "Villeurbanne"));

    await ctx.Customers.UpdateOneAsync(
        c => c.Email == "claire@bankflux.fr",
        Builders<Customer>.Update.Inc(c => c.LoyaltyPoints, 10));

    var active = await ctx.Accounts.FindOneAndUpdateAsync<Account>(
        a => a.Status == "pending",
        u.Set(a => a.Status, "active"),
        new FindOneAndUpdateOptions<Account> { ReturnDocument = ReturnDocument.After });
    if (active is not null)
        Console.WriteLine($"Compte activé : {active.AccountNumber} → {active.Status}");

    var suppr = await ctx.Accounts.DeleteOneAsync(a => a.AccountNumber == "FR76-3000-1007-9412-0008");
    Console.WriteLine($"Comptes supprimés : {suppr.DeletedCount}");

    var compte = await ctx.Accounts.Find(a => a.AccountNumber == "FR76-3000-1007-9412-0001").FirstAsync();
    Console.WriteLine($"Nouveau solde : {compte.Balance} €");
}

// ───────────────────────────────────────────────────────────────
//  Atelier 4.1 — Lecture référencée
// ───────────────────────────────────────────────────────────────
async Task LireReferenceAsync(MongoContext ctx)
{
    var account = await ctx.Accounts.Find(a => a.AccountNumber == "FR76-3000-1007-9412-0001").FirstAsync();
    var customer = await ctx.Customers.Find(c => c.Id == account.CustomerId).FirstAsync();
    var ops = await ctx.Transactions.Find(t => t.AccountId == account.Id)
        .SortByDescending(t => t.Date)
        .Limit(20)
        .ToListAsync();

    Console.WriteLine($"{customer.FullName} — {account.AccountNumber} — {ops.Count} opérations récentes");
}

// ───────────────────────────────────────────────────────────────
//  Atelier 4.2 — Validation serveur ($jsonSchema)
// ───────────────────────────────────────────────────────────────
async Task TesterValidationAsync(MongoContext ctx)
{
    try
    {
        await ctx.Accounts.InsertOneAsync(new Account
        {
            CustomerId = "665100000000000000000001",
            AccountNumber = "FR76-INVALIDE",
            Type = "checking",
            Balance = -10m
        });
        Console.WriteLine("Inséré (validateur non posé ?).");
    }
    catch (MongoWriteException ex)
    {
        Console.WriteLine($"Refusé par le validateur : {ex.WriteError?.Message}");
    }
}

// ───────────────────────────────────────────────────────────────
//  Atelier 4.2 — Dépôt avec garde C#
// ───────────────────────────────────────────────────────────────
async Task DeposerAsync(MongoContext ctx)
{
    await DepositAsync(ctx, "FR76-3000-1007-9412-0001", 200m);

    try
    {
        await DepositAsync(ctx, "FR76-3000-1007-9412-0001", -50m);
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"Refusé : {ex.Message}");
    }
}

async Task DepositAsync(MongoContext ctx, string accountNumber, decimal amount)
{
    if (amount <= 0) throw new ArgumentException("Le montant doit être positif.", nameof(amount));

    await ctx.Accounts.UpdateOneAsync(
        a => a.AccountNumber == accountNumber,
        Builders<Account>.Update.Inc(a => a.Balance, amount));
}

// ───────────────────────────────────────────────────────────────
//  Atelier 4.3 — Création des index
// ───────────────────────────────────────────────────────────────
async Task CreerIndexAsync(MongoContext ctx)
{
    // ── 1. Reset  index ────────────────────────────────────────────────
    await ctx.Customers.Indexes.DropAllAsync();
    await ctx.Accounts.Indexes.DropAllAsync();
    await ctx.Transactions.Indexes.DropAllAsync();
    await ctx.Branches.Indexes.DropAllAsync();



    await ctx.Customers.Indexes.CreateOneAsync(new CreateIndexModel<Customer>(
        Builders<Customer>.IndexKeys.Ascending(c => c.Email),
        new CreateIndexOptions { Unique = true, Name = "idx_customers_email" }));

    await ctx.Accounts.Indexes.CreateOneAsync(new CreateIndexModel<Account>(
        Builders<Account>.IndexKeys.Ascending(a => a.AccountNumber),
        new CreateIndexOptions { Unique = true, Name = "idx_accounts_number" }));

    await ctx.Transactions.Indexes.CreateOneAsync(new CreateIndexModel<Transaction>(
        Builders<Transaction>.IndexKeys.Ascending(t => t.AccountId).Descending(t => t.Date),
        new CreateIndexOptions { Name = "idx_transactions_account_date" }));

    await ctx.Branches.Indexes.CreateOneAsync(new CreateIndexModel<Branch>(
        Builders<Branch>.IndexKeys.Geo2DSphere(b => b.Location),
        new CreateIndexOptions { Name = "idx_branches_location" }));

    Console.WriteLine("\nIndex sur Transactions :");
    using var cursor = await ctx.Transactions.Indexes.ListAsync();
    foreach (var ix in await cursor.ToListAsync())
        Console.WriteLine($"  → {ix["name"]}");

    Console.WriteLine("\n✅ Index créés avec succès.");
}

 async Task ExpliquerAsync(MongoContext ctx)
{
    var accId = "665200000000000000000001";   // un compte qui a des transactions

    var explain = await ctx.Db.RunCommandAsync<BsonDocument>(new BsonDocument
        {
            { "explain", new BsonDocument
                {
                    { "find", "transactions" },
                    { "filter", new BsonDocument("accountId", new ObjectId(accId)) },
                    { "sort", new BsonDocument("date", -1) }
                }
            },
            { "verbosity", "executionStats" }
        });

    var stats = explain["executionStats"];
    Console.WriteLine($"Documents retournés : {stats["nReturned"]}");
    Console.WriteLine($"Documents examinés  : {stats["totalDocsExamined"]}");
    Console.WriteLine($"Étape gagnante      : {explain["queryPlanner"]["winningPlan"]["inputStage"]["stage"]}");
}

 //───────────────────────────────────────────────────────────────
 // Atelier 4.3 — Transaction Simuler un transfert
 //───────────────────────────────────────────────────────────────

async Task TransfertAsync(MongoContext ctx, string fromNumber, string toNumber, decimal montant)
{
    if (montant <= 0)
        throw new ArgumentException("Le montant doit être strictement positif.");

using var session = await ctx.Client.StartSessionAsync();
session.StartTransaction();
try
{
    var u = Builders<Account>.Update;

    // 1) Débit conditionnel (solde >= montant)
    var debit = await ctx.Accounts.UpdateOneAsync(session,
        a => a.AccountNumber == fromNumber && a.Balance >= montant,
        u.Inc(a => a.Balance, -montant));
    if (debit.ModifiedCount == 0)
        throw new InvalidOperationException("Solde insuffisant ou compte source introuvable.");

    // 2) Crédit du compte destination
    var credit = await ctx.Accounts.UpdateOneAsync(session,
        a => a.AccountNumber == toNumber,
        u.Inc(a => a.Balance, montant));
    if (credit.ModifiedCount == 0)
        throw new InvalidOperationException("Compte destination introuvable.");

    // 3) Journalisation des deux opérations
    var from = await ctx.Accounts.Find(session, a => a.AccountNumber == fromNumber).FirstAsync();
    var to = await ctx.Accounts.Find(session, a => a.AccountNumber == toNumber).FirstAsync();

    await ctx.Transactions.InsertManyAsync(session, new[]
    {
            new Transaction { AccountId = from.Id!, Type = "transfer", Amount = -montant, Label = $"Virement vers {toNumber}"   },
            new Transaction { AccountId = to.Id!,   Type = "transfer", Amount =  montant, Label = $"Virement de {fromNumber}" }
        });

    // 4) Commit
    await session.CommitTransactionAsync();
    Console.WriteLine($"Virement de {montant} € : {fromNumber} → {toNumber} OK");
}
catch (Exception ex)
{
    await session.AbortTransactionAsync();
    Console.WriteLine($"Virement annulé : {ex.Message}");
    throw;
}
}
await TransfertAsync(ctx, "FR76-3000-1007-9412-0001", "FR76-3000-1007-9412-0002", 150m);
await TransfertAsync(ctx, "FR76-3000-1007-9412-0003", "FR76-3000-1007-9412-0004", 200m);

var bulk = new List<Transaction>();
var rnd = new Random(42);
var accountIds = new[]
{
    "665100000000000000000010",
    "665100000000000000000011",
    "665100000000000000000012"
};
for (int i = 0; i < 500; i++)
{
    bulk.Add(new Transaction
    {
        AccountId = accountIds[rnd.Next(accountIds.Length)],
        Type = "transfer",
        Amount = rnd.Next(10, 1000),
        Label = $"Virement automatique #{i}",
        Date = DateTime.UtcNow.AddDays(-rnd.Next(365))
    });
}
await ctx.Transactions.InsertManyAsync(bulk);
Console.WriteLine("500 transactions insérées via mongos.");


//───────────────────────────────────────────────────────────────
// Atelier 7 — Aggregation c#
//───────────────────────────────────────────────────────────────

var top = await ctx.Accounts.Aggregate()
    .Match(a => a.Status == "active")
    .Group(a => a.CustomerId, g => new {
        CustomerId = g.Key,
        Patrimoine = g.Sum(a => a.Balance),
        NbComptes = g.Count()
    })
    .SortByDescending(x => x.Patrimoine)
    .Limit(5)                                      
    .AppendStage<BsonDocument>(                    
        "{ $lookup: { from: 'customers', localField: '_id', " +
        "foreignField: '_id', as: 'client' } }"
    )
    .AppendStage<BsonDocument>("{ $unwind: '$client' }")
    .AppendStage<BsonDocument>(                    
        "{ $project: { _id: 0, client: '$client.fullName', " +
        "patrimoine: '$Patrimoine', nbComptes: '$NbComptes' } }"
    )
    .As<BsonDocument>()
    .ToListAsync();
foreach (var d in top)
    Console.WriteLine($"{d["client"]["fullName"]} : {d["patrimoine"]} €");