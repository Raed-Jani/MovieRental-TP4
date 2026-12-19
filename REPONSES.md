<div style="text-align:center; margin-top:140px">

# TP4 : Compte rendu
<!-- omit from toc -->
**Frameworks de développement 2026-27**

Architecture en couches, Repository générique et Identity

**Travail individuel : Raed Jani**

Classe : GL3

Dépôt Git : https://github.com/Raed-Jani/MovieRental-TP4

</div>

<div style="page-break-after: always;"></div>

## Table des matières
<!-- omit from toc -->
- [TP4 : Compte rendu](#tp4--compte-rendu)
  - [Table des matières](#table-des-matières)
  - [Partie I](#partie-i)
    - [Q1 : Erreur à la résolution du repository générique](#q1--erreur-à-la-résolution-du-repository-générique)
    - [Q2 : Où appeler `SaveChangesAsync()` ?](#q2--où-appeler-savechangesasync-)
    - [Q3 : Pourquoi `IReviewRepository` n'hérite-t-il pas d'`IGenericRepository<T>` ?](#q3--pourquoi-ireviewrepository-nhérite-t-il-pas-digenericrepositoryt-)
    - [I.4 et I.5 : méthodes de service](#i4-et-i5--méthodes-de-service)
    - [I.5 : Requêtes LINQ avancées (n°4) : SQL généré](#i5--requêtes-linq-avancées-n4--sql-généré)
    - [Q4 : Requête traversant deux contextes (`GetRentalHistoryAsync`)](#q4--requête-traversant-deux-contextes-getrentalhistoryasync)
    - [Q5 : `MovieService` enregistré en singleton (captive dependency)](#q5--movieservice-enregistré-en-singleton-captive-dependency)
  - [Partie II : Identity](#partie-ii--identity)
    - [Q6 : Où placer Identity ?](#q6--où-placer-identity-)
    - [II.1 : Inscription avec ville et politique de mot de passe](#ii1--inscription-avec-ville-et-politique-de-mot-de-passe)
    - [Q7 : Ordre de `UseAuthentication()` et `UseAuthorization()`](#q7--ordre-de-useauthentication-et-useauthorization)
    - [Q8 : Deux écritures dans deux bases (inscription et création du client)](#q8--deux-écritures-dans-deux-bases-inscription-et-création-du-client)
    - [II.3 : Rôles et données initiales](#ii3--rôles-et-données-initiales)
    - [II.4 : Autorisation](#ii4--autorisation)
    - [Q9 : Utilisateur non connecté et utilisateur sans le bon rôle](#q9--utilisateur-non-connecté-et-utilisateur-sans-le-bon-rôle)
    - [II.5 Scénario complet : louer un film](#ii5-scénario-complet--louer-un-film)
    - [Q10 : Concurrence (deux clients, même film)](#q10--concurrence-deux-clients-même-film)
    - [Q11 : Accès à la location d'un autre client](#q11--accès-à-la-location-dun-autre-client)
  - [Partie III : Scénarios](#partie-iii--scénarios)
    - [Scénario 1 : anonyme, catalogue](#scénario-1--anonyme-catalogue)
    - [Scénario 2 : anonyme, Mes locations](#scénario-2--anonyme-mes-locations)
    - [Scénario 3 : inscription avec ville](#scénario-3--inscription-avec-ville)
    - [Scénario 4 : location d'un film disponible](#scénario-4--location-dun-film-disponible)
    - [Scénario 5 : même client, même film](#scénario-5--même-client-même-film)
    - [Scénario 6 : client sur `Genre/Create`](#scénario-6--client-sur-genrecreate)
    - [Scénario 7 : l'admin crée un genre](#scénario-7--ladmin-crée-un-genre)
    - [Scénario 8 : liste des utilisateurs](#scénario-8--liste-des-utilisateurs)
  - [Ce qui n'a pas marché et comment je l'ai résolu](#ce-qui-na-pas-marché-et-comment-je-lai-résolu)

<div style="page-break-after: always;"></div>

## Partie I

### Q1 : Erreur à la résolution du repository générique

**Ce que j'ai observé**

En injectant `IGenericRepository<Movie>` dans `MovieController` et en ouvrant `/Movie`, l'application lève, à la première requête, l'exception suivante :

```
InvalidOperationException: Unable to resolve service for type
'Microsoft.EntityFrameworkCore.DbContext' while attempting to activate
'CinemaApp.Repositories.GenericRepository`1[Movie]'.
```

![Erreur Q1](docs/q1-erreur.png)

**Explication**

`AddDbContext<ApplicationDbContext>` et `AddDbContext<RentalDbContext>` enregistrent dans le conteneur d'injection de dépendances les types exacts `ApplicationDbContext` et `RentalDbContext`. Le type de base `DbContext` n'est enregistré nulle part, et le conteneur ne cherche pas de type dérivé compatible : il résout uniquement les types enregistrés. Or `GenericRepository<T>` demandait un `DbContext` dans son constructeur, donc la résolution échoue.

La difficulté vient du fait que la solution possède deux contextes. Même en enregistrant `DbContext` comme alias, il faudrait choisir lequel. Avec un alias vers `ApplicationDbContext`, `IGenericRepository<Movie>` fonctionnerait, mais `IGenericRepository<Rental>` recevrait le contexte du catalogue, qui ne connaît pas l'entité `Rental` (elle appartient à `RentalDbContext`, base `CinemaRentalDb`). Le conteneur ne peut pas deviner le bon contexte à partir du seul type `T`.

**Solution retenue : paramètre de type supplémentaire `TContext`**

```csharp
public class GenericRepository<T, TContext> : IGenericRepository<T, TContext>
    where T : class
    where TContext : DbContext
{
    protected readonly TContext _context;
    public GenericRepository(TContext context) { ... }
}
```

Enregistrement :

```csharp
builder.Services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));
```

Utilisation : `IGenericRepository<Movie, ApplicationDbContext>` ou `IGenericRepository<Rental, RentalDbContext>`. Le conteneur sait alors exactement quel contexte injecter, car `TContext` est un type réellement enregistré.

**Justification par rapport aux alternatives**

- **Repositories spécifiques par contexte** (`CatalogRepository<T>`, `RentalRepository<T>`) : cela fonctionne, mais impose de dupliquer la même logique générique dans deux familles de classes. Il faut en créer une de plus à chaque nouveau contexte, ce qui va contre l'intérêt du repository générique.
- **Enregistrement manuel par entité** (une ligne `AddScoped` avec factory pour chaque `T`) : le résultat est correct, mais on perd l'enregistrement générique en une ligne, et on risque d'oublier d'enregistrer une nouvelle entité.

Le paramètre `TContext` garde une seule implémentation, une seule ligne d'enregistrement, et rend explicite dans la signature la base de données utilisée. Son seul inconvénient est une signature plus longue, acceptable ici. De plus, la dépendance reste vérifiée à la compilation grâce à la contrainte `where TContext : DbContext`.

**Vérification**

Après correction, la page `/Movie` s'affiche normalement et l'injection de `IGenericRepository<Movie, ApplicationDbContext>` est résolue.

### Q2 : Où appeler `SaveChangesAsync()` ?

Trois emplacements sont possibles :

- **Dans le repository** : chaque opération (`AddAsync`, `Update`...) serait enregistrée immédiatement, donc dans sa propre transaction. Un service qui enchaîne deux écritures (par exemple ajouter un film puis modifier un genre) ne peut plus garantir que les deux réussissent ensemble : si la seconde échoue, la première est déjà en base.
- **Dans le service** : cela permet de grouper les écritures, mais le service doit alors connaître le `DbContext`, ce qui viole la règle Controller → Service → Repository → DbContext.
- **Dans une classe dédiée (Unit of Work)** : c'est l'option retenue.

Le repository se contente de préparer les changements (`Add`, `Update`, `Remove` ne touchent pas la base). Le service orchestre plusieurs opérations puis appelle une seule fois `SaveChangesAsync()` via `IUnitOfWork<TContext>`, ce qui envoie tous les changements en une seule transaction : tout réussit ou tout échoue.

Cela fonctionne car le `DbContext` est enregistré en *scoped* : le repository et l'Unit of Work reçoivent la même instance pendant une requête, donc le `SaveChangesAsync` valide les changements préparés par le repository.

```csharp
public class UnitOfWork<TContext> : IUnitOfWork<TContext> where TContext : DbContext
{
    private readonly TContext _context;
    public UnitOfWork(TContext context) => _context = context;
    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => _context.SaveChangesAsync(ct);
}
```

Comme la solution a deux contextes (Q1), il y a un Unit of Work par contexte (`IUnitOfWork<ApplicationDbContext>`, `IUnitOfWork<RentalDbContext>`). **Limite :** cela ne rend pas atomique une opération qui touche les deux bases à la fois (voir Q8 et Q10).

### Q3 : Pourquoi `IReviewRepository` n'hérite-t-il pas d'`IGenericRepository<T>` ?

Les avis sont stockés dans MongoDB, qui n'a ni `DbContext`, ni `DbSet`, ni suivi des modifications (*change tracking*). `IGenericRepository<T, TContext>` est conçu pour EF Core, et en hériter pose plusieurs problèmes :

1. **Contrainte de type impossible** : `TContext` est contraint par `where TContext : DbContext`. Il n'existe aucun `DbContext` pour MongoDB, donc l'interface ne peut tout simplement pas être instanciée pour les avis.
2. **Sémantique différente** : `Update(T)` et `Remove(T)` ne font que marquer une entité suivie par EF, et le changement n'est écrit qu'au `SaveChangesAsync()` (Unit of Work, Q2). Avec MongoDB, chaque opération (`InsertOneAsync`, `DeleteOneAsync`...) est envoyée immédiatement et il n'y a pas de suivi. De même, `Query()` retourne un `IQueryable` traduit en SQL, alors que le driver MongoDB utilise ses propres filtres et pipelines d'agrégation.
3. **Principe de substitution de Liskov** (et ségrégation des interfaces) : hériter obligerait à implémenter des méthodes qui n'ont pas de sens pour MongoDB, par exemple en levant `NotSupportedException`. Une interface qui promet des opérations qu'elle ne peut pas tenir est un mauvais contrat.
4. **Besoins différents** : l'accès aux avis est spécifique (avis d'un film, insertion, moyenne par agrégation) et n'a pas besoin du CRUD générique. De plus, l'identifiant d'un document MongoDB (`ObjectId`) n'est pas du même type que les clés `int`/`Guid` du reste de l'application.

`IReviewRepository` est donc une interface indépendante, avec seulement les opérations utiles. Elle garde la même **règle d'architecture** (le service dépend d'une abstraction, jamais du client MongoDB directement), sans prétendre être un repository EF Core.

### I.4 et I.5 : méthodes de service

Les requêtes qui portent une règle métier sont écrites dans la couche Service, en syntaxe méthode. Les repositories ne fournissent que l'accès aux données (`IQueryable<T> Query()`). Aucun contrôleur ne référence plus un `DbContext` (`git grep -n "DbContext" -- Controllers` ne renvoie aucun résultat).

| N° | Méthode | Service | Opérateurs |
|---|---|---|---|
| 1 | `GetMoviesByGenreNameAsync` | `MovieService` | `Include`, `Where` |
| 2 | `GetAllOrderedAsync` | `MovieService` | `OrderBy`, `ThenBy` |
| 3 | `GetByGenreIdAsync` | `MovieService` (via `IMovieRepository`) | `Where`, `Include` |
| 4 | `GetAvailableByGenreAsync` | `MovieService` | `Where`, `OrderBy`/`ThenBy`, `Skip`, `Take`, `CountAsync` |
| 5 | `GetMovieListAsync` | `MovieService` | `Select` vers `MovieListItemVm` |
| 6 | `GetMovieCountByGenreAsync` | `GenreService` | `GroupBy`, `Count`, `OrderByDescending` |
| 7 | `SearchAsync` | `MovieService` | `Where` chaînés sur `IQueryable` |
| 8 | `CanDeleteGenreAsync` | `GenreService` | `Any` |
| 9 | `GetLastRentalsAsync` | `RentalService` | `OrderByDescending`, `Take` |
| 10 | `GetMostRentedMoviesAsync` | `RentalService` | `GroupBy`, `Count`, `Take` |
| 11 | `GetNeverRentedMoviesAsync` | `RentalService` | `Distinct`, `Contains` (deux contextes) |
| 12 | `GetAverageRentalsPerCustomerAsync` | `RentalService` | `Count`, `Average` |

### I.5 : Requêtes LINQ avancées (n°4) : SQL généré

**Version correcte** (`IQueryable` composé, `ToListAsync()` en dernier), page 2 avec 2 films par page :

```sql
DECLARE @__p_0 int = 2;

SELECT [t].[Id], [t].[GenreId], [t].[IsAvailable], [t].[Name], [t].[RowVersion], [g].[Id], [g].[Name]
FROM (
    SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name], [m].[RowVersion]
    FROM [Movies] AS [m]
    WHERE [m].[IsAvailable] = CAST(1 AS bit)
    ORDER BY [m].[Name]
    OFFSET @__p_0 ROWS FETCH NEXT @__p_0 ROWS ONLY
) AS [t]
INNER JOIN [Genres] AS [g] ON [t].[GenreId] = [g].[Id]
ORDER BY [t].[Name]
```

La pagination apparaît dans la clause `OFFSET ... ROWS FETCH NEXT ... ROWS ONLY` : `Skip` devient l'`OFFSET`, `Take` devient le `FETCH NEXT` (le même paramètre `@__p_0` sert aux deux ici, car `Skip` et `Take` valent tous deux 2). Le filtre `IsAvailable` et le tri sont dans le `WHERE` et le `ORDER BY`.

**Version avec `ToList()` trop tôt :**

```sql
SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name], [m].[RowVersion], [g].[Id], [g].[Name]
FROM [Movies] AS [m]
INNER JOIN [Genres] AS [g] ON [m].[GenreId] = [g].[Id]
```

**Comparaison.** Dans la seconde version, le SQL ne contient ni `WHERE`, ni `ORDER BY`, ni pagination : toute la table `Movies` est lue, puis le filtre, le tri et la pagination sont faits en mémoire par LINQ to Objects. Dans la première version, l'exécution est **différée** : tant qu'on n'appelle pas `CountAsync()` ou `ToListAsync()`, on ne fait que composer l'arbre d'expression, et EF Core le traduit en un seul SQL optimisé. Dans la seconde, `ToListAsync()` provoque une exécution **immédiate** : on transfère toute la table pour n'en afficher qu'une page, ce qui ne passe pas à l'échelle.

### Q4 : Requête traversant deux contextes (`GetRentalHistoryAsync`)

**Pourquoi un seul SQL est impossible.**

`Rental` appartient à `RentalDbContext` (base `CinemaRentalDb`, schéma `rental`) et `Movie` à `ApplicationDbContext` (base `CinemaDb`). Ce sont deux modèles EF distincts, chacun avec sa propre connexion. Une requête LINQ est traduite en **une seule instruction SQL**, exécutée par la connexion d'**un seul contexte**, et chaque contexte ne connaît que les entités de son propre modèle : un `join` entre `Rentals` et `Movies` ne peut donc pas être traduit en un seul SQL. Même si les deux bases sont sur la même instance, seul du SQL écrit à la main avec des noms à trois parties (`CinemaDb.dbo.Movies`) pourrait les joindre, et EF Core ne sait pas le générer à partir de deux contextes. De plus, `Rental.MovieId` n'est qu'une référence **logique** (TP3) : aucune clé étrangère ne relie les deux bases.

**Stratégie retenue : deux requêtes, puis assemblage en mémoire.**

1. Charger les locations du client dans `RentalDbContext` :

```sql
SELECT [r].[Id], [r].[CustomerId], [r].[MovieId], [r].[RentedAt]
FROM [rental].[Rentals] AS [r]
WHERE [r].[CustomerId] = @__customerId_0
ORDER BY [r].[RentedAt] DESC
```

2. Récupérer les films de **toutes** ces locations en une seule requête, dans `ApplicationDbContext`, grâce à `Contains` sur la liste des `MovieId` (dédoublonnée par `Distinct()`) :

```sql
SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name], [m].[RowVersion]
FROM [Movies] AS [m]
WHERE [m].[Id] IN (
    SELECT [m0].[value]
    FROM OPENJSON(@__movieIds_0) WITH ([value] int '$') AS [m0]
)
```

3. Assembler le résultat en mémoire : les films sont placés dans un dictionnaire `MovieId → titre` (`ToDictionaryAsync`), puis chaque location est associée à son titre avec `GetValueOrDefault`. Si le film a été supprimé du catalogue (ce que l'absence de clé étrangère autorise), le titre affiché est « (film supprimé) » au lieu d'une exception.

EF Core 8 transmet la liste des identifiants sous la forme d'un seul paramètre JSON (`OPENJSON(@__movieIds_0)`) plutôt que d'un `IN (1, 2, 3, ...)` avec un paramètre par valeur.

**Le risque « N+1 » à éviter.**

Une version naïve ferait une requête pour les locations (1), puis une requête `FindAsync(movieId)` **pour chaque location** (N) afin de retrouver le titre : 1 + N allers-retours vers la base. Avec 1 000 locations, cela ferait 1 001 requêtes, et le temps de réponse augmenterait avec le nombre de locations.

Ma version en fait **toujours 2**, quel que soit le nombre de locations, parce que le `Contains` regroupe tous les identifiants dans une seule requête. Le journal EF Core le confirme : pour un appel à `GetRentalHistoryAsync`, on observe exactement deux commandes, l'une sur `[rental].[Rentals]` et l'autre sur `[Movies]`.

**Limite.** Cette stratégie n'est pas atomique ni cohérente entre les deux bases : un film peut être supprimé entre les deux requêtes. Ici, c'est sans gravité, car la requête est en lecture seule et le cas du film manquant est géré.

### Q5 : `MovieService` enregistré en singleton (captive dependency)

**Ce que j'ai observé.**

En remplaçant `AddScoped<IMovieService, MovieService>()` par `AddSingleton<IMovieService, MovieService>()`, l'application refuse de démarrer en environnement Development :

```
System.AggregateException: Some services are not able to be constructed
(Error while validating the service descriptor 'ServiceType: CinemaApp.Services.IMovieService
Lifetime: Singleton ImplementationType: CinemaApp.Services.MovieService':
Cannot consume scoped service 'CinemaApp.Repositories.IMovieRepository'
from singleton 'CinemaApp.Services.IMovieService'.)
```

![Erreur au démarrage](docs/q5-demarrage.png)

**Explication : la *captive dependency*.**

Une dépendance « captive » apparaît quand un service à longue durée de vie (ici un singleton, créé une seule fois pour toute l'application) reçoit dans son constructeur un service à durée de vie plus courte (ici `IMovieRepository`, donc `ApplicationDbContext`, tous deux *scoped*, c'est-à-dire créés une fois par requête HTTP). Le singleton garde sa référence pour toujours : le service scoped est « capturé » et sa durée de vie est prolongée de force jusqu'à celle du singleton. Le `DbContext` créé lors de la première requête serait alors réutilisé par **toutes** les requêtes suivantes, jusqu'à l'arrêt de l'application.

**Pourquoi c'est dangereux.**

Un `DbContext` est conçu pour une unité de travail courte et n'est **pas thread-safe** :

- des requêtes simultanées utiliseraient la même instance en parallèle, ce qui provoque des erreurs aléatoires ;
- son *change tracker* accumule indéfiniment les entités chargées (fuite mémoire) et continue de servir des données **périmées** ;
- les modifications en attente d'un utilisateur pourraient être enregistrées par le `SaveChangesAsync()` d'un autre ;
- la connexion à la base reste retenue tant que l'application tourne.

**Reproduction du comportement.**

La détection est faite par la validation des durées de vie, active par défaut seulement en Development (`ValidateScopes` et `ValidateOnBuild`). Pour voir l'effet réel, je l'ai désactivée temporairement (`UseDefaultServiceProvider`), puis j'ai envoyé 20 requêtes simultanées sur `/Movie` depuis la console du navigateur :

```javascript
await Promise.all(Array.from({length: 20}, () => fetch('/Movie').then(r => r.status)))
```

- avec le singleton : **5 réponses `500` sur 20**, les 15 autres en `200`. Le résultat varie d'un essai à l'autre, car l'erreur dépend du chevauchement des requêtes ;
- avec `AddScoped` : 20 réponses `200`.

![20 requêtes simultanées avec le singleton](docs/q5-20requetes.png)

Exception relevée dans le terminal :

```
System.InvalidOperationException: A second operation was started on this context
instance before a previous operation completed. This is usually caused by different
threads concurrently using the same instance of DbContext.
```

**Conclusion et règle retenue.**

Un service ne doit dépendre que de services de durée de vie **égale ou plus longue** que la sienne (singleton → singleton ; scoped → scoped ou singleton ; transient → n'importe lequel). `MovieService`, qui dépend d'un `DbContext` scoped, doit donc être *scoped*. À l'inverse, `ReviewRepository` peut rester singleton, car il ne contient qu'un `MongoClient`, conçu pour être partagé et thread-safe, et ne dépend d'aucun service scoped.

En production, la validation des scopes est désactivée par défaut : l'erreur ne serait pas signalée au démarrage, et c'est au développeur de respecter cette règle.

## Partie II : Identity

### Q6 : Où placer Identity ?

J'ai choisi un **troisième contexte dédié**, `AppIdentityDbContext` (base `CinemaIdentityDb`), plutôt que d'ajouter Identity à `ApplicationDbContext` (catalogue) ou à `RentalDbContext` (locations).

Chaque contexte de la solution correspond à **une responsabilité** : le catalogue (films, genres), les locations (clients, abonnements, locations) et, désormais, l'identité (comptes, mots de passe hachés, rôles). Placer les tables `AspNet*` dans l'un des deux autres mélangerait des préoccupations sans lien métier. Un contexte séparé permet aussi :

- d'isoler les données sensibles (droits d'accès, sauvegardes et chiffrement propres) ;
- d'avoir un historique de migrations indépendant (`Migrations/Identity`), sans polluer ceux du catalogue et des locations ;
- de remplacer ou de faire évoluer le système d'authentification sans toucher aux données métier.

**Conséquence sur `ApplicationUser`.** La propriété `CustomerId` référence un `Customer` situé dans une **autre base**. Une clé étrangère entre deux bases n'est pas possible (comme pour `Rental.MovieId` au TP3) : c'est donc une référence **logique**, dont la cohérence est garantie par le code et non par SQL Server. Elle est nullable, ce qui prépare la création paresseuse du client (Q8).

**Tables créées par la migration `InitIdentity`** (base `CinemaIdentityDb`) :

![Tables AspNet*](docs/q6-tables-identity.png)

La table `AspNetUsers` contient les colonnes ajoutées par `ApplicationUser`, `City` (`nvarchar`, nullable) et `CustomerId` (`int`, nullable) :

![Colonnes de AspNetUsers](docs/q6-colonnes-aspnetusers.png)

### II.1 : Inscription avec ville et politique de mot de passe

La politique est configurée par `Configure<IdentityOptions>` : 8 caractères minimum, au moins un chiffre et une majuscule. Elle s'applique à deux niveaux :

- le formulaire d'inscription (`[StringLength(100, MinimumLength = 8)]` dans `InputModel`) refuse un mot de passe trop court avant l'envoi ;
- Identity (`UserManager.CreateAsync`) applique les règles sur les chiffres et les majuscules.

La capture ci-dessous montre le refus par Identity d'un mot de passe sans chiffre ni majuscule.

![Mot de passe trop court refusé par le formulaire](docs/ii1-motdepasse-refuse.png)


Le champ **Ville** est ajouté au formulaire (`InputModel`, vue et `OnPostAsync`). L'utilisateur est bien enregistré avec sa ville :

![Utilisateur en base](docs/ii1-utilisateur-ville.png)

### Q7 : Ordre de `UseAuthentication()` et `UseAuthorization()`

`UseAuthentication()` lit le cookie de session et remplit `HttpContext.User`. `UseAuthorization()` vérifie ensuite si cet utilisateur a le droit d'accéder à l'endpoint (`[Authorize]`, rôles). L'autorisation dépend du résultat de l'authentification : elle doit donc s'exécuter **après**.

**Test.** Connecté en `admin@cinema.com`, j'ai ouvert `/Genre/Create` (`[Authorize(Roles = "Admin")]`) avec les deux ordres :

| Ordre | Résultat observé |
|---|---|
| `UseAuthentication()` puis `UseAuthorization()` | `200`, la page s'affiche |
| `UseAuthorization()` puis `UseAuthentication()` | `302` vers `/Identity/Account/Login?ReturnUrl=%2FGenre%2FCreate` : **redirigé vers la connexion alors que je suis connecté en administrateur** |

**État initial.** Mon `Program.cs` ne contenait pas `UseAuthentication()` : seul `UseAuthorization()` était présent. L'application fonctionnait malgré tout, car depuis .NET 7 `WebApplication` insère automatiquement le middleware d'authentification lorsque des services d'authentification sont enregistrés, ce qui est le cas avec `AddDefaultIdentity`. J'ai ajouté `UseAuthentication()` explicitement avant `UseAuthorization()` (c'est la pratique recommandée), puis j'ai inversé les deux appels pour le test.

![Ordre correct](docs/q7-ordre-correct.png)

![Ordre inversé](docs/q7-ordre-inverse.png)

**Explication.** Avec l'ordre inversé, `HttpContext.User` n'a pas encore été rempli quand l'autorisation s'exécute : l'utilisateur est vu comme anonyme, même avec un cookie valide, et le serveur le renvoie s'identifier. L'authentification s'exécute ensuite, mais trop tard.

**Danger.** Aucune erreur n'est levée : l'application compile et démarre, et les pages publiques fonctionnent. Seules les pages protégées échouent, donc le défaut passe inaperçu si on teste uniquement des pages ouvertes à tous. L'ordre doit toujours être : `UseRouting()`, `UseAuthentication()`, `UseAuthorization()`, puis les endpoints.

### Q8 : Deux écritures dans deux bases (inscription et création du client)

**Le problème.**

L'utilisateur (`CinemaIdentityDb`) et le client (`CinemaRentalDb`) sont écrits dans deux bases différentes, sans transaction commune. Si la seconde écriture échoue, l'utilisateur existe mais n'a aucun client : il peut se connecter, mais toute location échoue (« Client introuvable »). Les deux bases ne peuvent pas être validées de façon atomique.

**Deux stratégies.**

1. **Compensation** : si la création du client échoue, on supprime l'utilisateur déjà créé. Inconvénients : la compensation peut elle-même échouer (on retombe alors dans l'état incohérent), et l'utilisateur doit se réinscrire alors qu'il n'a rien fait de mal.
2. **Création paresseuse** : l'inscription ne dépend plus de la seconde écriture. Le client est créé à la première location, si `CustomerId` est nul.

**Stratégie implémentée : tentative à l'inscription, création paresseuse en filet.**

La méthode `EnsureCustomerAsync` (`UserCustomerService`) crée le client dans `RentalDbContext`, puis enregistre son identifiant dans `ApplicationUser.CustomerId`. Elle est appelée à l'inscription dans un `try/catch`, et elle est appelée de nouveau dans `RentalController.Louer`, avant toute location. Elle est **idempotente** : si le lien existe déjà et que le client existe réellement, elle ne fait rien.

Je la juge la plus robuste pour trois raisons :

- l'état « utilisateur sans client » devient un état valide et réparable automatiquement, au lieu d'une panne ;
- aucune opération ne repose sur une compensation qui pourrait échouer à son tour (si le lien échoue après la création du client, on essaie de supprimer le client, et un client orphelin éventuel reste inoffensif, car personne ne peut s'en servir) ;
- l'ordre « utilisateur d'abord » est volontaire : la plupart des échecs (mot de passe refusé, e-mail déjà pris) surviennent à cette étape, avant toute écriture dans l'autre base.

**Cas nominal.**

À l'inscription de `test2@example.com`, un client est créé dans `CinemaRentalDb` (Id 3, abonnement Standard) et son identifiant est stocké dans `AspNetUsers.CustomerId` :

![Utilisateur avec CustomerId](docs/q8-nominal-identity.png)

![Client créé dans la base des locations](docs/q8-nominal-rental.png)

L'utilisateur `test@example.com`, créé avant cette fonctionnalité, garde `CustomerId = NULL` : le client sera créé à sa première location (création paresseuse).

**Preuve de la robustesse (échec forcé).**

J'ai forcé un échec de la seconde écriture en utilisant un type d'abonnement inexistant (`MembershipTypeId = 999`, ce qui viole la clé étrangère de `rental.Customers`). L'inscription de `test3@example.com` réussit quand même, son `CustomerId` reste `NULL`, et aucune ligne n'est ajoutée à `rental.Customers` :

![Utilisateur sans client après échec](docs/q8-echec-base.png)

![Aucun client ajouté](docs/q8-echec-rental.png)

L'erreur est journalisée dans le terminal :

![Erreur journalisée](docs/q8-echec-terminal.png)

### II.3 : Rôles et données initiales

Au démarrage, `IdentitySeeder.SeedAsync` crée les rôles `Admin` et `Customer` ainsi qu'un compte administrateur, seulement s'ils n'existent pas (opération idempotente : plusieurs démarrages ne créent aucun doublon). Les nouveaux inscrits reçoivent le rôle `Customer`.

**Le mot de passe de l'administrateur n'apparaît ni dans le code ni dans un `appsettings.json` versionné.** Il est stocké dans les *User Secrets*, dans un fichier situé hors du dépôt (`%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`) :

```
dotnet user-secrets init
dotnet user-secrets set "Admin:Email" "admin@cinema.com"
dotnet user-secrets set "Admin:Password" "<mot de passe>"
```

Il est lu par `IConfiguration`, comme n'importe quel réglage :

```csharp
var email = config["Admin:Email"];
var password = config["Admin:Password"];
```

Le système de configuration fusionne `appsettings.json`, les User Secrets (en Development) et les variables d'environnement : en production, la même clé est fournie par la variable `Admin__Password`, sans modifier le code. Si les valeurs sont absentes, le compte n'est pas créé et un avertissement est journalisé. Limite : les User Secrets sont stockés en clair sur le poste du développeur, ce n'est pas du chiffrement, seulement un moyen de les garder hors du dépôt Git.

![Rôles et utilisateurs en base](docs/ii3-roles.png)

### II.4 : Autorisation

| Ressource | Règle appliquée |
|---|---|
| Liste et détails des films | `[AllowAnonymous]` |
| Création, édition, suppression de Movie | `[Authorize(Roles = "Admin")]` |
| Liste des genres | `[AllowAnonymous]` |
| Création de Genre | `[Authorize(Roles = "Admin")]` (sur la classe) |
| Liste et création des clients | `[Authorize(Roles = "Admin")]` |
| Louer un film, Mes locations, Détails d'une location | `[Authorize]` (sur la classe `RentalController`) |
| Ajout d'un avis | `[Authorize]` |
| Liste des utilisateurs (e-mail, ville) | `[Authorize(Roles = "Admin")]` (`UserManagementController`) |

Les attributs sont posés action par action sur `MovieController` : un `[Authorize(Roles = "Admin")]` sur la classe se cumulerait avec celui d'une action et rendrait `AddReview` réservé aux administrateurs.

### Q9 : Utilisateur non connecté et utilisateur sans le bon rôle

Test sur des actions réservées à l'administrateur (`[Authorize(Roles = "Admin")]` : `/Genre/Create`, `/Customer`) :

| Utilisateur | Comportement observé |
|---|---|
| Anonyme | `302` vers `/Identity/Account/Login?ReturnUrl=%2FGenre%2FCreate`, puis `200` (page de connexion) |
| Connecté sans le rôle Admin (`test2@example.com`) | `302` vers `/Identity/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate`, puis `200` (page « accès refusé ») |
| Admin | `200`, page affichée |

![Anonyme redirigé vers la connexion](docs/q9-anonyme.png)

![Client sans le rôle : accès refusé](docs/q9-client.png)

**Explication.** Ce sont deux situations différentes :

- Un utilisateur non connecté n'est pas **authentifié** : le serveur ne sait pas qui il est. Il lui demande de s'identifier (*challenge*) et le redirige vers la page de connexion, avec `ReturnUrl` pour revenir ensuite à la page demandée.
- Un utilisateur connecté sans le bon rôle est authentifié mais pas **autorisé** : le serveur sait qui il est et refuse l'accès (*forbid*). Le renvoyer vers la connexion serait absurde, puisque se reconnecter ne lui donnerait pas le rôle : il est redirigé vers `AccessDenied`.

L'authentification par cookie transforme ces deux réponses en redirections `302`. Pour une API, on obtiendrait directement `401 Unauthorized` (non authentifié) et `403 Forbidden` (non autorisé).

### II.5 Scénario complet : louer un film

**Action `POST /Rental/Louer/{movieId}`** (`[Authorize]` et `[ValidateAntiForgeryToken]`) :

1. L'utilisateur courant est obtenu par `_userManager.GetUserId(User)` : l'identité vient de la session, jamais du formulaire. Si le client n'existe pas encore, il est créé à ce moment-là (`EnsureCustomerAsync`, création paresseuse de la Q8).
2. `RentalService.RentAsync` vérifie que le film existe, qu'il est disponible (`IsAvailable`) et que le client existe.
3. Il passe `IsAvailable` à `false` dans `ApplicationDbContext (catalogue)`, puis crée le `Rental` dans `RentalDbContext (locations)`. Si la seconde écriture échoue, `IsAvailable` est remis à `true` (compensation).
4. L'utilisateur est redirigé vers **Mes locations**, qui ne renvoie que les locations de l'utilisateur courant.

### Q10 : Concurrence (deux clients, même film)

**Scénario.** Deux clients cliquent sur « Louer » au même instant :

| Temps | Client A | Client B |
|---|---|---|
| t1 | lit le film : `IsAvailable = true` | |
| t2 | | lit le film : `IsAvailable = true` |
| t3 | écrit `IsAvailable = false`, crée sa location | |
| t4 | | écrit `IsAvailable = false` (aucune erreur), crée sa location |

Le défaut est un *check-then-act* non atomique : la vérification (« le film est-il disponible ? ») et l'écriture sont deux opérations séparées, et rien n'empêche l'état de changer entre les deux. Les deux clients passent la vérification, et la seconde écriture n'est pas refusée, car un `UPDATE ... WHERE Id = @id` réussit même si la ligne a déjà changé.

**Reproduction sans protection.** Pour garantir le chevauchement, j'ai lancé les deux locations en parallèle, chacune dans son propre scope (un `DbContext` n'est pas thread-safe), avec une pause de 500 ms entre la lecture et l'écriture. Les écritures n'ont aucune condition sur `RowVersion`. Résultat : **les deux clients reçoivent `Ok=True`**, et `rental.Rentals` contient **deux locations pour le film 6** (clients 1 et 2), créées à la même milliseconde.

![Deux succès](docs/q10-sans-protection.png)

![Deux lignes dans rental.Rentals](docs/q10-sans-protection-base.png)

**Protection : concurrence optimiste avec `RowVersion`.** `Movie` possède une colonne `[Timestamp] RowVersion`, que SQL Server change à chaque modification. EF Core ajoute sa valeur d'origine à la condition de l'`UPDATE` :

```sql
UPDATE [Movies] SET [IsAvailable] = @p0
OUTPUT INSERTED.[RowVersion]
WHERE [Id] = @p1 AND [RowVersion] = @p2;
```

Si quelqu'un a modifié le film entre-temps, la condition ne correspond plus : **0 ligne** est mise à jour et EF Core lève `DbUpdateConcurrencyException`.

**Reproduction avec protection.** Avec le même test (mêmes deux requêtes simultanées, même pause de 500 ms), un seul client réussit (ici le client 1) ; l'autre reçoit « Un autre utilisateur vient de louer ce film. ». Le client qui l'emporte varie d'un essai à l'autre, car l'ordre d'arrivée des écritures n'est pas déterministe.

![Un succès et un refus](docs/q10-avec-protection.png)

![Une seule ligne](docs/q10-avec-protection-base.png)

**Comportement attendu quand l'exception est levée.** Elle est interceptée dans `RentalService.RentAsync` :

- aucune location n'est créée : l'étape 2 (création du `Rental`) n'est jamais atteinte, donc aucune compensation n'est nécessaire ;
- l'utilisateur reçoit un message métier, « Un autre utilisateur vient de louer ce film », et la page du film s'affiche avec le film indisponible ;
- le `DbContext` étant *scoped*, il disparaît à la fin de la requête : aucune donnée périmée n'est conservée, et une nouvelle tentative relit l'état réel ;
- c'est la stratégie « la base gagne » : on refuse la seconde opération. Écraser (« le client gagne ») reviendrait à louer deux fois.

**Limite.** `RowVersion` protège la ligne du catalogue, pas l'atomicité entre les deux bases : si l'étape 2 échoue après l'étape 1, la compensation (Q8) reste nécessaire. Le même jeton protège aussi l'action `Edit` d'un film.

Le code de test (version sans protection, action de déclenchement et pause) a été supprimé après les captures.

### Q11 : Accès à la location d'un autre client

**La faille.** J'ai ajouté `Rental/Details/{id}`, protégée par `[Authorize]`. Connecté en `test2@example.com` (client 3), j'ai remplacé dans l'URL l'identifiant de ma location par `5`, qui est la location de Youssef Trabelsi (client 2) : la page affiche **le nom et l'e-mail de ce client**.

![Lecture de la location d'un autre client](docs/q11-faille.png)

`[Authorize]` vérifie seulement que l'utilisateur est **authentifié**, pas qu'il a le droit de voir **cette** ressource. L'action prenait l'identifiant dans l'URL et chargeait la location sans se demander à qui elle appartient. Comme les identifiants sont des entiers consécutifs, un attaquant peut tous les énumérer (`1, 2, 3, ...`).

**Nom de la vulnérabilité.** C'est une **IDOR** (*Insecure Direct Object Reference*, référence directe non sécurisée à un objet), qui relève de la catégorie **Broken Access Control** (contrôle d'accès défaillant), en tête du Top 10 OWASP.

**Correction : contrôle de propriété côté service.** L'identité du demandeur est déterminée par le serveur à partir de la session (`GetUserId(User)` puis `CustomerId`), jamais à partir de la requête. Le service ne renvoie la location que si elle appartient à ce client :

```csharp
.FirstOrDefaultAsync(r => r.Id == rentalId && r.CustomerId == customerId);
```

Le contrôle est dans la **couche service** et non dans la vue ou le contrôleur seul, pour qu'il s'applique à tous les appelants. Si la location n'existe pas ou appartient à quelqu'un d'autre, la réponse est la même, `404` : on ne révèle pas l'existence d'une ressource à qui n'y a pas droit.

**Après correction**, ma propre location (n° 7) s'affiche toujours, et la location n° 5 d'un autre client renvoie 404.

![Ma propre location s'affiche toujours](docs/q11-corrige-ok.png)

![La location d'un autre client : 404](docs/q11-corrige.png)

**Remarques.** Rendre les identifiants moins prévisibles (GUID) n'est pas une correction : il ne s'agit que d'obscurité, et le contrôle de propriété reste indispensable. Si un administrateur devait pouvoir consulter toutes les locations, on ajouterait une exception explicite par rôle.

## Partie III : Scénarios

| N° | Scénario | Résultat attendu | Résultat observé |
|---|---|---|---|
| 1 | Anonyme ouvre le catalogue | Liste affichée, pas de lien « Mes locations » | Conforme (capture 1) |
| 2 | Anonyme tente `/Rental/MesLocations` | Redirection vers la connexion | Conforme (capture 2) |
| 3 | Inscription avec ville | Utilisateur + client créés | Conforme (voir ci-dessous) |
| 4 | Client loue un film disponible | Location créée, film indisponible | Conforme (voir ci-dessous) |
| 5 | Même client loue le même film | Refus avec message métier | Conforme (capture 5) |
| 6 | Client tente `Genre/Create` | Accès refusé | Conforme (capture 6) |
| 7 | Admin crée un genre | Succès | Conforme (capture 7) |
| 8 | Admin ouvre la liste des utilisateurs | E-mails et villes affichés | Conforme (capture 8) |

### Scénario 1 : anonyme, catalogue

![Catalogue en anonyme, sans lien Mes locations](docs/scenario-1.png)

### Scénario 2 : anonyme, Mes locations

Redirection vers `/Identity/Account/Login?ReturnUrl=%2FRental%2FMesLocations`.

![Redirection vers la connexion](docs/scenario-2.png)

### Scénario 3 : inscription avec ville

L'utilisateur est créé avec sa ville, puis son client est créé dans la base des locations et lié par `CustomerId` (voir aussi la Q8).

![Utilisateur avec ville et CustomerId](docs/q8-nominal-identity.png)

![Client créé dans rental.Customers](docs/q8-nominal-rental.png)

### Scénario 4 : location d'un film disponible

La location apparaît dans « Mes locations ». L'indisponibilité du film est visible dans le scénario 5.

![Location enregistrée](docs/scenario-4.png)

### Scénario 5 : même client, même film

Un second clic sur « Louer » est refusé par le service avec le message « Ce film est déjà loué. ».C'est le film llllll, loué par `test2@example.com` à 9:09 PM (visible sur la capture du scénario 4)

![Refus métier](docs/scenario-5.png)

### Scénario 6 : client sur `Genre/Create`

Un client connecté (`test2@example.com`) est redirigé vers `AccessDenied` (voir la Q9).

![Accès refusé pour un client](docs/q9-client.png)

### Scénario 7 : l'admin crée un genre

![Genre créé par l'administrateur](docs/scenario-7.png)

### Scénario 8 : liste des utilisateurs

![Liste des utilisateurs (admin)](docs/scenario-8.png)

## Ce qui n'a pas marché et comment je l'ai résolu

| Problème | Cause | Résolution |
|---|---|---|
| C# Dev Kit exigeait le SDK .NET 10 | L'extension a été mise à jour et demande le SDK 10 pour elle-même | Installation du SDK 10 en parallèle du SDK 8. Le projet reste en `net8.0`, les SDK cohabitent |
| `A using clause must precede all other elements` dans `Program.cs` | J'avais placé `using CinemaApp.Repositories;` au milieu du fichier | Déplacé tout en haut, avec les autres `using` |
| `_context does not exist` dans `MovieController` | J'avais créé un second constructeur, alors que le contrôleur en avait déjà un avec `_db` | Un seul constructeur : le paramètre `repo` ajouté à celui qui existait |
| `CS0122 : '_dbSet' is inaccessible due to its protection level` | Le champ était `private` dans `GenericRepository`, donc invisible pour `MovieRepository` | Champs passés en `protected` |
| `Services/` vide sur GitHub | Git ne versionne pas les dossiers vides, et mes anciens services étaient dans `Models/services/` | Services déplacés dans `Services/` avec des interfaces |
| `No DbContext named 'AppIdentityDbContext' was found` | La classe n'existait pas encore (étapes de mise en place incomplètes) | Création de `ApplicationUser`, `AppIdentityDbContext`, de la chaîne `DefaultConnection3` et de la migration |
| La base `CinemaIdentityDb` introuvable dans l'extension SQL | La migration n'avait jamais été appliquée, et j'avais choisi « SQL Login » | `dotnet ef database update --context AppIdentityDbContext`, puis connexion en *Windows Authentication* |
| Scaffolding Identity en échec (1) : « Install ... Microsoft.EntityFrameworkCore.Tools » | Le paquet n'était pas dans le projet | `dotnet add package Microsoft.EntityFrameworkCore.Tools --version 8.0.*` |
| Scaffolding Identity en échec (2) : « `--userClass` cannot be used when using an existing DbContext » | Mon `AppIdentityDbContext` hérite déjà de `IdentityDbContext<ApplicationUser>` | Option `--userClass` retirée |
| Commande du scaffolder coupée en deux : « ApplicationUser: command not found » | La commande avait été collée sur deux lignes | Relancée sur une seule ligne, avec les guillemets |
| 9 avertissements de nullabilité dans `Register.cshtml.cs` | J'avais ajouté `#nullable enable` dans un fichier généré avec `#nullable disable` | Directive retirée et `City` déclaré sans `?` |
| Q7 : `UseAuthentication()` absent de `Program.cs` | Le middleware n'était pas appelé explicitement : seul `UseAuthorization()` était présent. Les rôles fonctionnaient quand même, car .NET 8 ajoute l'authentification automatiquement quand des services d'authentification sont enregistrés (`AddDefaultIdentity`) | Ajout explicite de `UseAuthentication()` avant `UseAuthorization()`. Pour la Q7, j'ai ensuite inversé volontairement les deux appels pour observer la redirection vers la connexion d'un administrateur connecté, puis remis l'ordre correct (voir la Q7) |
| Mot de passe de l'administrateur à ne pas versionner | Un secret dans le code ou dans `appsettings.json` serait visible dans Git | User Secrets, lus via `IConfiguration`, et `git grep` du mot de passe : aucun résultat |
| Q5 : exception `A second operation was started on this context instance` | `MovieService` en singleton capturait un `DbContext` scoped | Retour à `AddScoped` (voir la Q5) |
| Q10 : impossible de reproduire la double location par un simple test | La seconde requête arrivait après la première et voyait déjà « loué » | Pause de 500 ms entre la lecture et l'écriture, code de test supprimé après les captures |
| Q11 : une location d'un autre client lisible en changeant l'URL | `[Authorize]` ne contrôle que l'authentification, pas la propriété de la ressource | Filtre `CustomerId` dans le service, réponse 404 |