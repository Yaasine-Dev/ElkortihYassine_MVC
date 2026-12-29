# Plateforme E-Learning

Application web ASP.NET Core MVC permettant de consulter des formations, de suivre les leçons, de passer des quiz et de gérer des comptes apprenant, formateur et administrateur.

## Prérequis

- .NET 10 SDK
- PostgreSQL (local ou accessible depuis votre machine)
- `dotnet-ef` 10.0.16 pour gérer les migrations
- L’exécutable Tailwind CSS autonome fourni à la racine du projet (`tailwindcss.exe`), uniquement pour reconstruire les styles

## Installation locale

Ouvrez PowerShell dans le dossier `ElkortihYassine_MVC`.

### 1. Configurer PostgreSQL

Créez une base vide (par exemple `elkortihiyassine_mvc`), puis renseignez sa chaîne de connexion dans les secrets locaux du projet :

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=elkortihiyassine_mvc;Username=VOTRE_UTILISATEUR;Password=VOTRE_MOT_DE_PASSE" --project .\ElkortihYassine_MVC.csproj
```

Ne placez pas de véritable mot de passe dans le dépôt. Les secrets utilisateur sont stockés hors du projet.

### 2. Configurer les comptes de démonstration

En environnement `Development`, le seeder crée les trois comptes ci-dessous. Définissez leurs e-mails et mots de passe localement avant de démarrer l’application ; les mots de passe doivent satisfaire la politique Identity (au moins 8 caractères).

```powershell
dotnet user-secrets set "SeedUsers:Admin:Email" "admin@elearning.local" --project .\ElkortihYassine_MVC.csproj
dotnet user-secrets set "SeedUsers:Admin:Password" "CHOISISSEZ_UN_MOT_DE_PASSE" --project .\ElkortihYassine_MVC.csproj
dotnet user-secrets set "SeedUsers:Instructor:Email" "formateur@elearning.local" --project .\ElkortihYassine_MVC.csproj
dotnet user-secrets set "SeedUsers:Instructor:Password" "CHOISISSEZ_UN_MOT_DE_PASSE" --project .\ElkortihYassine_MVC.csproj
dotnet user-secrets set "SeedUsers:Student:Email" "apprenant@elearning.local" --project .\ElkortihYassine_MVC.csproj
dotnet user-secrets set "SeedUsers:Student:Password" "CHOISISSEZ_UN_MOT_DE_PASSE" --project .\ElkortihYassine_MVC.csproj
```

Choisissez trois mots de passe distincts et remplacez les valeurs d’exemple avant d’exécuter les commandes. En développement, le seeder ajoute aussi cinq catégories, dix formations publiées avec chapitres, leçons et quiz, puis quelques inscriptions. Les données existantes ne sont pas recréées à chaque démarrage.

Le chatbot nécessite également une clé API pour répondre. Renseignez-la dans les secrets utilisateur si vous souhaitez l’utiliser :

```powershell
dotnet user-secrets set "Chatbot:ApiKey" "VOTRE_CLE_API" --project .\ElkortihYassine_MVC.csproj
```

L’adresse de l’API et le nom du modèle sont configurés dans `appsettings.json` sous `Chatbot`; ne mettez jamais la clé dans ce fichier.

### 3. Installer l’outil EF et appliquer les migrations

Si `dotnet-ef` n’est pas déjà installé :

```powershell
dotnet tool install --global dotnet-ef --version 10.0.16
```

Puis, depuis le dossier du projet :

```powershell
dotnet ef database update
```

### 4. Compiler Tailwind CSS

Pour une compilation ponctuelle :

```powershell
.\tailwindcss.exe -i .\Styles\input.css -o .\wwwroot\css\site.css --config .\tailwind.config.js
```

Pendant le développement, lancez le mode surveillance dans un terminal séparé :

```powershell
.\tailwindcss.exe -i .\Styles\input.css -o .\wwwroot\css\site.css --config .\tailwind.config.js --watch
```

### 5. Démarrer l’application

```powershell
dotnet run --launch-profile https
```

Ouvrez ensuite <https://localhost:7041>. Si nécessaire, approuvez le certificat HTTPS de développement avec `dotnet dev-certs https --trust`. Le profil HTTP est disponible sur <http://localhost:5108>.

Pour vérifier la compilation .NET :

```powershell
dotnet build --configuration Release
```

## Comptes de test

| Rôle | Adresse par défaut à configurer | Mot de passe |
|---|---|---|
| Administrateur | `admin@elearning.local` | Celui défini dans `SeedUsers:Admin:Password` |
| Formateur | `formateur@elearning.local` | Celui défini dans `SeedUsers:Instructor:Password` |
| Apprenant | `apprenant@elearning.local` | Celui défini dans `SeedUsers:Student:Password` |

Les mots de passe ne sont pas fournis dans le code ni dans ce dépôt : utilisez les commandes User Secrets ci-dessus.
