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
| Rôles | **Admin** peut tout. **Propriétaire** tient les entrées et sorties, les tickets, les notes de frais et les membres. **Membre** consulte Les Coffres, les Participations et les Fournisseurs, sans rien modifier. **Visiteur**, proposé par défaut, n'a accès à rien en attendant qu'un Admin lui donne son rôle. Chacun peut créer son compte depuis la page de connexion : il est Visiteur, et ce rôle ne peut rien recevoir. L'Admin peut modifier ces rôles ou en créer, et choisir les onglets montrés à chacun. Nul ne peut donner un droit qu'il n'a pas, ni toucher à un rôle qui le dépasse. |
| Participation | Un apport vaut les septims versés plus la quantité à la valeur de participation au jour de l'apport. Un retrait la diminue. Sur un ticket d'achat ou une entrée en réserve, « Apporté par » crédite le membre de la quantité à la valeur de participation. |
| Catégories | Les marchandises se rangent par catégories numérotées en chiffres romains. En supprimer une laisse ses marchandises « sans catégorie ». |
| Tickets | Stocks et coffres ne bougent que lorsqu'un ticket est **validé**, et ne descendent jamais sous zéro. Un ticket porte sa date (jamais future) : c'est elle qui décide de la semaine où il compte. |
| Prestations | Un ticket peut porter sur un service rendu ou payé : il ne touche que les coffres. |
| Clients et fournisseurs | L'autre partie d'un ticket est ajoutée d'elle-même parmi les clients (vente, prestation rendue) ou les fournisseurs (achat, prestation payée), avec son historique. |
| Commandes récurrentes | Rien n'est automatique : « Créer le ticket » crée le ticket et avance l'échéance. |
| Notes de frais | Les septims ne sortent des coffres que lorsque la note est remboursée. |
| Semaine | Du Morndas au Sundas. Résultat = ventes + prestations rendues − achats − notes de frais − salaires − prestations payées. |
| Taxe | Un pourcentage par tranche, pris sur le bénéfice (les dépenses cochées sont déduites) ou sur le chiffre d'affaires, plus le loyer et la citoyenneté. L'Admin choisit dans le barème (« La Semaine », puis « Régler le barème ») les recettes comptées, les dépenses déduites, les tranches, le loyer, le prix d'une citoyenneté et leur nombre. Une semaine peut noter son propre loyer et son nombre de citoyennetés. Un seul paiement par semaine, au montant réellement payé. |
| Onglets | L'Admin les réorganise pour tout le clan (« Ranger les onglets »). |
| Hors registre | L'**Admin** seul peut faire entrer ou sortir septims et marchandises hors du registre. La ligne n'est lisible que des Admins (Chroniques, case « Mouvements secrets ») ; la semaine, les taxes, les participations et le rapport l'ignorent. Depuis Les Coffres (septims ou marchandises), depuis un ticket (case « Hors registre », appliqué aussitôt) ou par une commande récurrente hors registre, visible des seuls Admins. |
| Transformation | L'Admin écrit les recettes (ingrédients et produit fini tirés des marchandises). Fabriquer retire les ingrédients du stock et y ajoute le produit ; rien ne bouge si le stock ne suffit pas. L'onglet est réservé à l'Admin tant qu'il ne le donne pas à un rôle ; « En secret » reste à l'Admin. |
| Réglage des participations | L'Admin ajoute ou retire un montant (« Régler »), avec ou « Sans trace », sans toucher aux coffres ni aux stocks. |
| Matières fournies | L'Admin ajoute ou retire des matières à un membre (« Ajouter ou retirer »), avec ou « Sans trace ». « Ajouter au stock » fait suivre les réserves, « Compter dans la participation » ajoute ou retire leur valeur de participation du jour. Nul ne peut retirer plus que ce qui a été fourni. |
| Suppressions | Réservées à l'Admin. « Supprimer sans trace » efface un ticket, en remettant ou non les stocks et les septims. « Supprimer définitivement » retire un membre, dont le nom reste sur l'historique. « Purger la chronique » efface toutes les lignes en gardant coffres, stocks et participations. |
| Sessions | « Se déconnecter » déconnecte le membre de tous ses appareils. |
| Essais de connexion | 5 essais ratés par nom et par adresse (50 par nom au total) bloquent ce nom 5 minutes. |
| Dates | Affichées en calendrier de Tamriel, 2026 valant 4E 226. |
| Rapports | « Imprimer le rapport » ouvre l'impression du navigateur : choisir « Enregistrer au format PDF ». |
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
