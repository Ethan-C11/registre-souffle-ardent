# Registre du Souffle Ardent

Le registre d'un clan, tenu comme un grimoire de Bordeciel : coffres, compagnie, tickets, chroniques et taxes.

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

Au premier lancement, le registre propose de **fonder le clan** : ce premier compte est l'Admin.
Les tables sont créées et mises à jour au démarrage de l'API.

## Vérifier

```bash
cd backend && dotnet test       # demande la base démarrée, chaque test utilise sa propre base jetable
cd frontend && npm test && npm run build
```

## Règles du registre

| Sujet | Règle |
|---|---|
| Rôles | **Admin** peut tout. **Propriétaire** tient les entrées et sorties, les tickets, les notes de frais et les membres. **Membre** est employé : il achète et vend, par ticket ou commande récurrente. **Visiteur**, proposé par défaut, ne voit que les réserves et les prix de vente. L'Admin peut modifier ces rôles ou en créer, et choisir les onglets montrés à chacun. Nul ne peut accorder un privilège qu'il n'a pas, ni toucher à un rôle qui le dépasse. |
| Participation | Un apport vaut les septims versés plus la quantité à la valeur de participation au jour de l'apport. Un retrait la diminue. Sur un ticket d'achat ou une entrée en réserve, « Apporté par » crédite le membre de la quantité à la valeur de participation. |
| Catégories | Les marchandises se rangent par catégories numérotées en chiffres romains. En rayer une laisse ses marchandises « sans catégorie ». |
| Tickets | Stocks et coffres ne bougent que lorsqu'un ticket est **honoré**, et ne descendent jamais sous zéro. Un ticket porte sa date (jamais future) : c'est elle qui décide de la semaine où il compte. |
| Prestations | Un ticket peut porter sur un service rendu ou payé : il ne touche que les coffres. |
| Clients et fournisseurs | L'autre partie d'un ticket est inscrite d'elle-même parmi les clients (vente, prestation rendue) ou les fournisseurs (achat, prestation payée), avec son historique. |
| Commandes récurrentes | Rien n'est automatique : « Dresser le ticket » crée le ticket et avance l'échéance. |
| Notes de frais | Les septims ne sortent des coffres que lorsque la note est remboursée. |
| Semaine | Du Morndas au Sundas. Résultat = ventes + prestations rendues − achats − notes de frais − salaires − prestations payées. |
| Taxe | Taille progressive sur le bénéfice de la semaine, par tranches, plus le loyer et la citoyenneté. Chaque semaine note son loyer (à défaut, l'Agrément du secteur) et le nombre de citoyennetés (à défaut, le dernier noté). Tranches, secteurs et prix d'une citoyenneté sont définis par l'Admin (« La Semaine », puis « Définir les tranches et les secteurs ») ; aucun n'est prérempli. Une seule inscription par semaine, au montant réellement payé. |
| Onglets | L'Admin les réorganise pour tout le clan (« Ranger les onglets »). |
| Hors registre | L'**Admin** seul peut faire entrer ou sortir septims et marchandises sans rien inscrire : ni ligne, ni auteur, ni date. Seuls les stocks et les coffres changent ; la semaine, les taxes et les participations l'ignorent. Depuis Les Coffres (septims ou marchandises), depuis un ticket (case « Hors registre », appliqué aussitôt) ou par une commande récurrente hors registre, visible des seuls Admins. |
| Sessions | « Fermer le registre » déconnecte le membre de tous ses appareils. |
| Essais de connexion | 5 essais ratés par nom et par adresse (50 par nom au total) bloquent ce nom 5 minutes. |
| Dates | Affichées en calendrier de Tamriel, 2026 valant 4E 226. |
| Feuillets | « Tirer une copie scellée » ouvre l'impression du navigateur : choisir « Enregistrer au format PDF ». |
| Septims | Au centième près. |

## Héberger le registre

Le réglage par défaut vise un usage local. Pour le mettre en ligne :

1. `npm run build` dans `frontend/`, puis copier `frontend/dist/` dans `wwwroot/` à côté de l'API publiée
   (`dotnet publish -c Release`) : l'API sert alors le site avec ses en-têtes de protection.
2. Changer le mot de passe de la base (`POSTGRES_PASSWORD`) et donner la chaîne de connexion à l'API par
   `ConnectionStrings__Registre`. Hors développement, aucune n'est fournie.
3. Servir en HTTPS : hors développement, le cookie n'est envoyé que par ce biais. Un proxy inverse n'est cru
   sur l'adresse d'origine que s'il est sur la même machine.
4. Restreindre `AllowedHosts` à votre domaine, et fonder le clan avant d'ouvrir l'accès.

`Dockerfile`, `docker-compose.prod.yml` et `deploy/nginx.conf` font ces quatre étapes. Sur le serveur, avec le
dépôt dans `src/` et un fichier `.env` à côté contenant `POSTGRES_PASSWORD` :

```bash
docker compose -p registre-souffle-ardent --env-file .env -f src/docker-compose.prod.yml up -d --build
```
