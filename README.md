# CinemaApp: TP2 and TP3 (ASP.NET Core MVC, EF Core, MongoDB)

## Prerequisites
- .NET 8 SDK
- SQL Server LocalDB
- MongoDB Community Server (local, port 27017)
- EF tool: `dotnet tool install --global dotnet-ef --version 8.*`

## Run
```
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
dotnet run
```
Two contexts, so `--context` is required on every `dotnet ef` command.

## Architecture
- `ApplicationDbContext`: catalogue (Movie, Genre), database `CinemaDb`
- `RentalDbContext`: rentals (Customer, MembershipType, Rental), database `CinemaRentalDb`, schema `rental`
- MongoDB: customer reviews (database `CinemaReviews`, collection `reviews`)

## TP2
(Genre–Movie relation, Movie CRUD, sorting and pagination, second DbContext, MongoDB reviews)

## TP3
(Relations and DeleteBehavior, seed data, customers, movie rental across two databases, reviews and average rating)

## Réponses écrites

# Réponses écrites - TP2 et TP3

## TP2

### Relation Genre-Movie

`Movie` contient la clé étrangère `GenreId` et la propriété de navigation `Genre`. `Genre` contient `ICollection<Movie> Movies`.

EF Core déduit une relation un-à-plusieurs : un genre peut contenir plusieurs films, mais un film possède un seul genre. Comme `GenreId` n’est pas nullable, un film doit obligatoirement avoir un genre.

### CRUD de Movie

`Include(m => m.Genre)` charge le genre du film avec le film. Sans `Include`, la propriété `Genre` n’est pas chargée automatiquement.

Create et Edit utilisent une liste déroulante (`SelectList`) pour choisir le genre. Delete se fait en deux étapes : une page de confirmation en GET, puis une suppression en POST. Un GET ne doit jamais modifier les données.

`[ValidateAntiForgeryToken]` protège contre les attaques CSRF. `[Bind]` limite les propriétés reçues depuis le formulaire et protège contre le sur-postage.

### Tri et pagination

Le tri est fait avec `OrderBy` ou `OrderByDescending`. La pagination utilise `Skip` et `Take`.

La requête reste un `IQueryable`, donc EF Core traduit le tri et la pagination en SQL Server. Les données ne sont pas toutes chargées en mémoire.

### Deux DbContext

L’application utilise deux contextes et deux bases :

- `ApplicationDbContext` : catalogue des films et genres dans `CinemaDb`.
- `RentalDbContext` : clients, abonnements et locations dans `CinemaRentalDb`.

Chaque contexte possède ses propres tables et son propre historique de migrations. Avec deux contextes, il faut toujours préciser `--context` dans les commandes EF Core.

```powershell
dotnet ef migrations add NomMigration --context ApplicationDbContext
dotnet ef database update --context ApplicationDbContext
```

`HasDefaultSchema("rental")` place les tables de location dans le schéma `rental`.

Une clé étrangère ne peut pas relier deux bases différentes. Ainsi, `Rental.MovieId` est une référence logique vers un film ; sa validité est vérifiée par le code.

## TP3

### Finalisation des bases

`Customer` appartient au contexte de location avec `MembershipType` et `Rental`.

`ApplicationDbContext` conserve seulement les films et genres. `RentalDbContext` gère les clients, abonnements et locations.

### Clients : Include, ViewModel et AsNoTracking

Avec :

```csharp
.Include(c => c.MembershipType)
```

EF Core charge chaque client avec son type d’abonnement. La vue peut donc afficher le nom de l’abonnement et le pourcentage de remise.

Avec un ViewModel, on sélectionne seulement les colonnes nécessaires : nom, email, abonnement et remise. Cela évite de charger des données inutiles.

`AsNoTracking()` est utilisé pour les données en lecture seule. EF Core ne suit pas les objets chargés, ce qui réduit l’utilisation de mémoire et améliore les performances. En contrepartie, les modifications faites sur ces objets ne sont pas enregistrées automatiquement.

`ToQueryString()` permet d’afficher dans la console le SQL généré par EF Core.

### ModelState

`ModelState` contient les erreurs de liaison et de validation.

```csharp
ViewBag.Errors = ModelState.Values
    .SelectMany(v => v.Errors)
    .Select(e => e.ErrorMessage)
    .ToList();
```

Ce code rassemble toutes les erreurs dans une liste. La vue les affiche en haut du formulaire. Les balises `asp-validation-for` affichent aussi l’erreur à côté de chaque champ.

### Relations et DeleteBehavior

Les relations sont définies par les clés étrangères et les propriétés de navigation.

- `Genre → Movie` : un genre possède plusieurs films.
- `MembershipType → Customer` : un abonnement possède plusieurs clients.
- `Customer → Rental` : un client possède plusieurs locations.

Pour `Genre → Movie`, le projet utilise `DeleteBehavior.Restrict`. Un genre ne peut donc pas être supprimé s’il contient encore des films.

Pour `MembershipType → Customer` et `Customer → Rental`, le comportement actuel est `Cascade`. La suppression d’un parent supprime les enfants associés.

### Seed data

Le seed ajoute automatiquement des données initiales lors de l’application des migrations.

Le catalogue contient des genres et des films. La base de location contient les types d’abonnement et les clients.

Les clés primaires du seed doivent être fixes, même pour les identifiants `int`. EF Core utilise ces clés pour savoir quelle donnée ajouter, modifier ou supprimer dans les migrations suivantes.

Il ne faut pas utiliser `Guid.NewGuid()` dans `OnModelCreating`, car l’identifiant changerait à chaque exécution.

Pour les relations, on renseigne seulement les clés étrangères comme `GenreId` ou `MembershipTypeId`, et non les propriétés de navigation.

Chaque contexte seed uniquement ses propres tables.

### Location d’un film

La location modifie deux bases différentes :

1. Vérifier que le film existe et est disponible.
2. Mettre `IsAvailable` à `false` dans la base catalogue.
3. Ajouter une ligne `Rental` dans la base location.

Les deux bases ne partagent pas une transaction EF Core unique. Si la création de la location échoue après avoir rendu le film indisponible, le service remet le film à disponible : c’est une compensation.

`RowVersion` sert à la concurrence optimiste. Si deux utilisateurs essaient de louer le même film au même moment, une seule modification réussit. L’autre reçoit une `DbUpdateConcurrencyException`.

### MongoDB : avis clients

MongoDB stocke les avis des films. Un avis peut contenir une note, un commentaire, des tags, un spoiler ou une langue.

Les opérations demandées sont :

- récupérer les avis d’un film avec `Find` sur `MovieId` ;
- ajouter un avis avec `InsertOneAsync` ;
- calculer la moyenne des notes avec une agrégation MongoDB.

Le film est chargé depuis SQL Server et les avis depuis MongoDB. Ils sont réunis dans `MovieDetailsViewModel`.

| Élément | Catalogue | Location | Avis |
|---|---|---|---|
| Base | SQL Server | SQL Server | MongoDB |
| Données | Films et genres | Clients, abonnements, locations | Avis |
| Relations | Clés étrangères | Clés étrangères internes | Référence logique `MovieId` |
| Migrations | EF Core | EF Core, historique séparé | Pas de migration EF |
| Schéma | Tables fixes | Tables fixes | Documents flexibles |

MongoDB accepte des documents avec des champs différents. On peut donc ajouter `Spoiler` ou `Language` sans modifier une migration SQL.
