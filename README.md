# Système de gestion de stages
## Vue.js + C# (.NET 8) + PostgreSQL

Ce projet contient trois modules :

1. **Authentification** (Login / JWT / Dashboard par rôle / Déconnexion / routes protégées)
2. **Gestion des offres de stage** (formulaire de création + liste, persistées en PostgreSQL)
3. **Candidatures & Stagiaires** (acceptation de candidature → création automatique d'un dossier stagiaire)

## Critères d'acceptation couverts — Module Candidatures/Stagiaires

- Le bouton **"Créer un stagiaire"** apparaît uniquement pour les candidatures au statut **"Acceptée"**
- Les informations du candidat (**Nom, Prénom, Email, Téléphone**) sont **pré-remplies** (champs
  affichés en lecture seule) dans le formulaire de création du stagiaire
- Champs supplémentaires **obligatoires** demandés : **Département, Encadrant, Date de début, Date de fin**
- La création du dossier stagiaire **lie automatiquement** le stagiaire à l'offre de stage
  associée à la candidature (`StageOfferId` recopié côté serveur, non modifiable depuis le frontend)
- Après création, le statut de la candidature passe automatiquement à **"Stage en cours"**

## Structure du projet

```
projet-login/
├── backend/AuthApi/       -> API ASP.NET Core (C#), JWT + EF Core + PostgreSQL
└── frontend/               -> Application Vue 3 (Vite + Pinia + Vue Router)
```

## Comptes de démonstration (authentification)

| Email               | Mot de passe | Rôle  |
|----------------------|---------------|-------|
| admin@example.com    | Admin123!     | Admin |
| user@example.com     | User123!      | User  |

## Données de démonstration pré-chargées

Au premier démarrage, la base est automatiquement peuplée avec :
- 1 offre de stage : *"Développeur Full-Stack Junior"*
- 2 candidatures liées à cette offre :
  - **Yassine Ben Salah** → statut **"Acceptée"** (le bouton "Créer un stagiaire" est visible immédiatement)
  - **Sarra Trabelsi** → statut **"En attente"** (boutons "Accepter"/"Refuser" visibles)

Cela permet de tester le flux complet sans rien créer manuellement.

## Prérequis

- [.NET SDK 8.0](https://dotnet.microsoft.com/download)
- [Node.js 18+](https://nodejs.org/) et npm
- **PostgreSQL** installé et démarré

## 0. Préparer la base de données PostgreSQL

Crée une base nommée `stages_db` :
```bash
psql -U postgres -c "CREATE DATABASE stages_db;"
```
(ou via pgAdmin : clic droit sur "Databases" → Create → Database... → nom `stages_db`)

### Configurer la chaîne de connexion
Le fichier `backend/AuthApi/appsettings.json` contient :
```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=stages_db;Username=postgres;Password=postgres"
}
```
Adapte `Username` / `Password` / `Port` selon ta configuration PostgreSQL.

Au démarrage, l'application crée automatiquement toutes les tables (`StageOffers`,
`Candidatures`, `Stagiaires`) et insère les données de démonstration.

## 1. Lancer le backend (API C#)

```bash
cd backend/AuthApi
dotnet restore
dotnet run
```

L'API démarre sur **http://localhost:5000**. Swagger : **http://localhost:5000/swagger**.

## 2. Lancer le frontend (Vue.js)

Dans un **second terminal** :

```bash
cd frontend
npm install
npm run dev
```

L'application démarre sur **http://localhost:5173** (build déjà testé, aucune erreur).

## 3. Tester le module Candidatures/Stagiaires

1. Connecte-toi (`admin@example.com` / `Admin123!`)
2. Depuis le tableau de bord, clique sur **"Candidatures"**
3. Tu vois la candidature de **Sarra Trabelsi** avec le statut **"En attente"** et les boutons
   **Accepter** / **Refuser** → clique sur **Accepter**
4. Le statut passe à **"Acceptée"**, le bouton **"Créer un stagiaire"** apparaît
5. Clique dessus → un formulaire s'ouvre avec Nom/Prénom/Email/Téléphone **déjà pré-remplis
   et grisés** (non modifiables), et 4 champs vides à compléter : Département, Encadrant,
   Date de début, Date de fin
6. Laisse un champ obligatoire vide → un message d'erreur s'affiche, rien n'est envoyé
7. Remplis tout correctement et valide → un message de confirmation s'affiche, le statut de
   la candidature passe immédiatement à **"Stage en cours"**
8. Rafraîchis la page (F5) → le statut "Stage en cours" est toujours là (persisté en base)

Tu peux refaire le même test avec **Yassine Ben Salah**, déjà au statut "Acceptée" par défaut.

## Détails techniques

### Backend (C#)
- **Modèles** : `Candidature` (Nom, Prénom, Email, Téléphone, StageOfferId, Statut,
  DateCandidature) et `Stagiaire` (CandidatureId, StageOfferId, infos recopiées + Département,
  Encadrant, DateDebut, DateFin)
- **CandidaturesController** :
  - `GET /api/candidatures` → liste avec le titre de l'offre associée
  - `POST /api/candidatures` → création (utilisé par le formulaire de démo)
  - `PUT /api/candidatures/{id}/statut` → changement de statut (Accepter/Refuser)
- **StagiairesController** :
  - `POST /api/stagiaires` → logique métier principale :
    1. Vérifie que la candidature existe et a le statut **"Acceptée"** (sinon `400`)
    2. Vérifie qu'aucun stagiaire n'existe déjà pour cette candidature
    3. Recopie Nom/Prénom/Email/Téléphone depuis la candidature
    4. Lie automatiquement `StageOfferId` (recopié depuis la candidature, non modifiable
       depuis le frontend)
    5. Enregistre le stagiaire en base et **passe le statut de la candidature à
       "Stage en cours"** dans la même transaction
  - `GET /api/stagiaires` → liste des dossiers stagiaires créés
- Toutes les routes sont protégées par `[Authorize]` (JWT requis)
- Données de démonstration injectées via `HasData` dans `AppDbContext`

### Frontend (Vue 3)
- **Candidatures.vue** :
  - Liste des candidatures avec badges de statut colorés
  - Formulaire rapide pour ajouter une candidature de test
  - Boutons Accepter/Refuser pour les candidatures "En attente"
  - Bouton **"Créer un stagiaire"** conditionnel (`v-if="c.statut === 'Acceptée'"`)
  - Formulaire de création de stagiaire : champs candidat en `disabled` (pré-remplis,
    non modifiables), champs Département/Encadrant/DateDebut/DateFin avec validation
    avant soumission
  - Mise à jour immédiate de l'affichage après création (statut → "Stage en cours")
    sans recharger la page

## Build de production du frontend

```bash
cd frontend
npm run build
```

## ⚠️ Remarque sur le stockage du token JWT
Le token est stocké dans `localStorage` pour la simplicité de cette démo. Pour une sécurité
renforcée en production, préférez un cookie **HttpOnly + Secure + SameSite** généré par le backend.
