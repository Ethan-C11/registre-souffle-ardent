import type { Permission } from '@/features/auth/api'

export const PERMISSION_LABELS: Record<Permission, string> = {
  'register.view': 'Consulter le registre (sans cela : les participations seules)',
  'inventory.manage': 'Inscrire les marchandises, les prix et les catégories',
  'inventory.adjust': 'Corriger les réserves sans ticket',
  'movements.record': 'Consigner entrées et sorties',
  'members.manage': 'Accueillir et retirer les membres',
  'ranks.manage': 'Établir les rôles et leurs privilèges',
  'orders.manage': 'Rédiger et annuler les tickets',
  'orders.fulfill': 'Honorer les tickets',
  'suppliers.manage': 'Tenir les listes de clients et de fournisseurs',
  'expenses.submit': 'Déposer des notes de frais',
  'expenses.manage': 'Rembourser ou refuser les notes de frais',
  'salaries.pay': 'Verser les salaires',
  'taxes.manage': 'Établir le barème et inscrire les taxes',
  'reports.export': 'Tirer les feuillets de la semaine',
  'secret.access': "Lire et écrire à l'encre invisible",
}
