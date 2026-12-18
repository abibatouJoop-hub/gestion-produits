# Gestion de produits

Application CRUD de gestion de produits : une API **ASP.NET Core 9** avec base **PostgreSQL**, un frontend **Angular**, une authentification **Keycloak**, des logs structurés **Serilog** et un audit asynchrone par événements **Kafka**.

Projet réalisé dans le cadre du Master 1 Web Development.

## Fonctionnalités

- Création, lecture, modification et suppression de produits
- Authentification OAuth2 / OpenID Connect (Authorization Code + PKCE) via Keycloak
- Deux rôles : `admin` (tout, dont la suppression et la consultation de l'audit) et `user` (lecture, création, modification)
- Logs structurés avec identifiant de corrélation (`X-Correlation-Id`) et utilisateur
- Audit des créations, modifications et suppressions via Kafka, consultable sur `/api/audits` (admin)
- Documentation de l'API avec Swagger

## Technologies

| Couche | Outils |
|---|---|
| API | ASP.NET Core 9, Entity Framework Core, Swashbuckle |
| Base de données | PostgreSQL |
| Frontend | Angular (composants standalone, signals), keycloak-js |
| Identité | Keycloak 26 |
| Logs | Serilog (console, fichier JSON, Seq) |
| Messagerie | Apache Kafka 3.9 (KRaft), Confluent.Kafka |
| Infrastructure | Docker Compose |

## Architecture

1. Angular redirige l'utilisateur vers Keycloak pour la connexion et récupère un jeton JWT.
2. Chaque appel à l'API porte ce jeton (`Authorization: Bearer`).
3. L'API valide le jeton et le rôle, puis lit ou écrit dans PostgreSQL.
4. Après chaque écriture, l'API publie un événement dans le topic Kafka `produits-events`.
5. Un consommateur enregistre ces événements dans la table d'audit.
6. Serilog écrit les logs dans la console, un fichier et Seq.

## Prérequis

- SDK .NET 9
- Node.js et Angular CLI
- PostgreSQL (port 5432, base `gestionproduits`)
- Docker Desktop

## Démarrage

```bash
# 1. Services externes : Keycloak, Kafka, Seq
docker compose up -d

# 2. Base de données
cd GestionProduits.Api
dotnet ef database update

# 3. API
dotnet run --launch-profile https

# 4. Frontend (dans un autre terminal)
cd <dossier-angular>
npm install
ng serve
```

| Service | Adresse |
|---|---|
| Frontend Angular | http://localhost:4200 |
| API et Swagger | https://localhost:7143/swagger |
| Keycloak | http://localhost:8080 (admin / admin) |
| Seq (logs) | http://localhost:5341 |

## Comptes de test

| Utilisateur | Rôle | Mot de passe |
|---|---|---|
| aby | admin | à compléter |
| lala | user | à compléter |

Ces comptes sont destinés au développement uniquement.

## Vérification

Le script `verif.ps1` contrôle Keycloak, Kafka et Serilog :

```powershell
powershell -ExecutionPolicy Bypass -File .\verif.ps1
```

## Limites connues

- Double écriture base de données / Kafka : un événement peut être perdu si Kafka est indisponible (le pattern Outbox corrigerait cela).
- Livraison « au moins une fois » : un événement peut être traité deux fois.
- Configuration orientée développement : Keycloak en `start-dev`, HTTP, un seul broker Kafka.

## Auteur

Maby, Master 1 Web Development.