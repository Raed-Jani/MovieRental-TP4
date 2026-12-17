# TP4 : Compte rendu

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
    private readonly TContext _context;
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