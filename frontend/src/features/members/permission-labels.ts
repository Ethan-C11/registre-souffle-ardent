import type { Permission } from '@/features/auth/api'

export const PERMISSION_LABELS: Record<Permission, string> = {
  'register.view': 'Consulter le registre (sans cela : réserves, prix de vente et participations seuls)',
  'inventory.manage': 'Gérer les marchandises, les prix et les catégories',
  'inventory.adjust': 'Corriger les réserves sans ticket',
  'movements.record': 'Enregistrer les entrées et sorties',
  'members.manage': 'Ajouter et retirer les membres',
  'ranks.manage': 'Gérer les rôles et leurs droits',
  'orders.manage': 'Créer et annuler les tickets',
  'orders.fulfill': 'Valider les tickets',
  'suppliers.manage': 'Gérer les listes de clients et de fournisseurs',
  'expenses.submit': 'Ajouter des notes de frais',
  'expenses.manage': 'Rembourser ou refuser les notes de frais',
  'salaries.pay': 'Payer les salaires',
  'taxes.manage': 'Régler le barème et enregistrer les taxes',
  'reports.export': 'Imprimer le rapport de la semaine',
}
