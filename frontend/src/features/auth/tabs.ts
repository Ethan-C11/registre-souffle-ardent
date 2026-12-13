export type Tab =
  | 'coffres'
  | 'participations'
  | 'compagnie'
  | 'roles'
  | 'tickets'
  | 'commandes'
  | 'clients'
  | 'fournisseurs'
  | 'frais'
  | 'semaine'
  | 'chroniques'
  | 'feuillets'
  | 'transformation'

/** In the default order, which the admins may change. */
export const TABS: Record<Tab, string> = {
  coffres: 'Les Coffres',
  participations: 'Participations',
  compagnie: 'La Compagnie',
  roles: 'Rôles',
  tickets: 'Tickets',
  commandes: 'Commandes récurrentes',
  clients: 'Clients',
  fournisseurs: 'Fournisseurs',
  frais: 'Notes de frais',
  semaine: 'La Semaine',
  chroniques: 'Chroniques',
  feuillets: 'Rapports',
  transformation: 'Transformation',
}
