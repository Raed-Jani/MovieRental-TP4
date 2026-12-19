# CinemaApp : TP4 (architecture en couches, repository générique, Identity)

Application ASP.NET Core MVC (.NET 8) de location de films. Ce dépôt est la suite de **TP2 + TP3** (dépôt d'origine : https://github.com/Raed-Jani/cinema-app-tp2-tp3). Le TP4 y ajoute :

- une architecture en couches (Controller → Service → Repository → DbContext) avec un repository générique ;
- des requêtes LINQ avancées dans la couche service ;
- l'authentification et l'autorisation avec ASP.NET Core Identity (rôles `Admin` et `Customer`) ;
- le scénario « un client connecté loue un film ; l'administrateur gère le catalogue ».

**Compte rendu (réponses Q1 à Q11, SQL généré, captures des scénarios) : [REPONSES.md](REPONSES.md).**
Réponses des TP précédents : [REPONSES-TP2-TP3.md](REPONSES-TP2-TP3.md).

## Prérequis

- .NET 8 SDK
- SQL Server LocalDB
- MongoDB Community Server (local, port 27017)
- Outil EF : `dotnet tool install --global dotnet-ef --version 8.*`

## Installation et lancement

1. Créer la base de chaque contexte. Il y a **trois** contextes, donc `--context` est obligatoire sur chaque commande `dotnet ef` :

```
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
dotnet ef database update --context AppIdentityDbContext
```

2. Définir l'administrateur dans les **User Secrets** (le mot de passe n'est jamais versionné, voir plus bas) :

```
dotnet user-secrets set "Admin:Email" "admin@cinema.com"
dotnet user-secrets set "Admin:Password" "<un mot de passe de votre choix>"
```

Le mot de passe doit respecter la politique : 8 caractères minimum, au moins un chiffre et une majuscule.

3. Lancer l'application :

```
dotnet run
```

L'application écoute sur `http://localhost:5084` (voir `Properties/launchSettings.json`). Au démarrage, `IdentitySeeder` crée les rôles `Admin` et `Customer` et le compte administrateur s'ils n'existent pas. Si les secrets sont absents, un avertissement est journalisé et le compte n'est pas créé.

## Bases de données

| Contexte | Contenu | Base | Migrations |
|---|---|---|---|
| `ApplicationDbContext` | Catalogue (Movie, Genre) | `CinemaDb` | `Migrations/Catalog` |
| `RentalDbContext` | Clients, abonnements, locations (schéma `rental`) | `CinemaRentalDb` | `Migrations/Rental` |
| `AppIdentityDbContext` | Comptes, rôles (tables `AspNet*`) | `CinemaIdentityDb` | `Migrations/Identity` |
| MongoDB | Avis des clients | `CinemaReviews`, collection `reviews` | aucune |

Les chaînes de connexion sont dans `appsettings.json` (`DefaultConnection`, `DefaultConnection2`, `DefaultConnection3`, section `Mongo`). Aucune clé étrangère ne relie les bases : `Rental.MovieId` et `ApplicationUser.CustomerId` sont des références **logiques**.

## Architecture

```
Controllers  →  Services  →  Repositories  →  DbContext
```

Un contrôleur ne référence jamais un `DbContext`.

```
├─ Controllers/    MVC (Movie, Genre, Customer, Rental, Review, UserManagement)
├─ Services/       logique métier et requêtes LINQ (MovieService, GenreService, RentalService, ...)
├─ Repositories/   IGenericRepository<T, TContext>, IMovieRepository, IReviewRepository (MongoDB), IUnitOfWork<TContext>
├─ Data/           les trois DbContext, IdentitySeeder, données initiales
├─ Models/         entités (Movie, Genre, Customer, Rental, ApplicationUser, Review)
├─ ViewModels/     modèles de présentation
├─ Views/          vues Razor
└─ Areas/Identity/ pages Identity (Register, Login, Logout)
```

- Le repository générique prend un second paramètre de type `TContext`, afin que le conteneur d'injection sache quel contexte utiliser (voir la Q1).
- `SaveChangesAsync()` n'est appelé que dans les services, via `IUnitOfWork<TContext>` (voir la Q2).
- `ReviewRepository` (MongoDB) n'hérite pas du repository générique (voir la Q3).

## Rôles et accès

| Ressource | Règle |
|---|---|
| Liste et détails des films, liste des genres | Accès anonyme |
| Création, modification, suppression de films ; création de genres ; liste des clients | Rôle `Admin` |
| Liste des utilisateurs (e-mail, ville) | Rôle `Admin` |
| Louer un film, Mes locations, détails d'une location, ajout d'un avis | Utilisateur connecté |

À l'inscription, l'utilisateur reçoit le rôle `Customer`, et un client est créé dans la base des locations (création paresseuse à la première location si cette étape a échoué).

## Sécurité

- **Mot de passe de l'administrateur** : stocké dans les User Secrets (hors du dépôt), lu via `IConfiguration`. En production, utiliser la variable d'environnement `Admin__Password`.
- **Jetons anti-falsification** : `[ValidateAntiForgeryToken]` sur toutes les actions POST.
- **Contrôle de propriété** : un client ne peut consulter que ses propres locations (voir la Q11).
- **Concurrence** : `RowVersion` sur `Movie` empêche la double location d'un même film (voir la Q10).

## Historique

Une partie par commit au minimum : repository générique et Unit of Work, services et LINQ, Identity, rôles et autorisation, location et sécurité, compte rendu.