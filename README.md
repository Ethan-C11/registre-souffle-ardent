# Registre du Souffle Ardent

Le registre d'un clan, tenu comme un grimoire de Bordeciel : coffres, compagnie, contrats, chroniques et dîme.

- `frontend/` : React + TypeScript (Vite, Tailwind, TanStack Query, react-router)
- `backend/` : API C# (ASP.NET Core 10, Entity Framework Core)
- PostgreSQL via `docker-compose.yml`

## Lancer le registre

Il faut Docker, le SDK .NET 10 et Node 24.

Il faut deux terminaux ouverts en même temps, depuis la racine du projet.

```bash
# terminal 1 : la base, puis l'API sur http://localhost:5080
docker compose up -d --wait
dotnet run --project backend/src/Registre.Api
```

```bash
# terminal 2 : le registre sur http://localhost:5173
cd frontend
npm install
npm run dev
```

Au premier lancement, le registre propose de **fonder le clan** : ce premier compte est le chef.
Les tables sont créées et mises à jour au démarrage de l'API.

## Vérifier

```bash
cd backend && dotnet test       # demande la base démarrée, chaque test utilise sa propre base jetable
cd frontend && npm test && npm run build
```

## Règles du registre

| Sujet | Règle |
|---|---|
| Rangs | Chaque rang porte des privilèges. Nul ne peut accorder un privilège qu'il n'a pas, ni toucher à un rang qui le dépasse. |
| Participation | Un apport vaut les septims versés plus la quantité × la valeur de participation au jour de l'apport. Un retrait la diminue. |
| Contrats | Stocks et coffres ne bougent que lorsqu'un contrat est **honoré**, et ne descendent jamais sous zéro. |
| Engagements | Rien n'est automatique : « Dresser le contrat » crée le contrat et avance l'échéance. |
| Dîme | Un pourcentage des **ventes** de la semaine (Morndas à Sundas), arrondi au septim supérieur. Le montant est figé à l'inscription : raturez-la et réinscrivez-la si des ventes suivent. |
| Encre invisible | Les écrits secrets ne sont lisibles qu'avec le privilège **et** la chandelle approchée. Ils ne comptent ni dans la dîme ni dans les feuillets ordinaires, et sont numérotés à part (S-1, S-2…). |
| Coffres | Deux bourses séparées, officielle et secrète, qui ne descendent jamais sous zéro. Une dépense secrète ne puise que dans la bourse secrète. Pour y verser des septims du clan : une correction « retirer » à l'encre ordinaire, puis une correction « ajouter » à l'encre invisible. |
| Réserves | Les quantités à l'écran sont les vraies, mouvements secrets compris. |
| Sessions | « Fermer le registre » déconnecte le membre de tous ses appareils. |
| Essais de connexion | 5 essais ratés par nom et par adresse (50 par nom au total) bloquent ce nom 5 minutes. |
| Dates | Affichées en calendrier de Tamriel, 2026 valant 4E 201. |
| Feuillets | « Tirer une copie scellée » ouvre l'impression du navigateur : choisir « Enregistrer au format PDF ». |

## Héberger le registre

Le réglage par défaut vise un usage local. Pour le mettre en ligne :

1. `npm run build` dans `frontend/`, puis copier `frontend/dist/` dans `wwwroot/` à côté de l'API publiée
   (`dotnet publish -c Release`) : l'API sert alors le site avec ses en-têtes de protection.
2. Changer le mot de passe de la base (`POSTGRES_PASSWORD`) et donner la chaîne de connexion à l'API par
   `ConnectionStrings__Registre`. Hors développement, aucune n'est fournie.
3. Servir en HTTPS : hors développement, le cookie n'est envoyé que par ce biais. Un proxy inverse n'est cru
   sur l'adresse d'origine que s'il est sur la même machine.
4. Restreindre `AllowedHosts` à votre domaine, et fonder le clan avant d'ouvrir l'accès.
