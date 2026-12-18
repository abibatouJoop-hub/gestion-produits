import { Routes } from '@angular/router';
import { ProduitsListComponent } from './produits-list/produits-list.component';
import { ProduitFormComponent } from './produit-form/produit-form.component';

export const routes: Routes = [
  { path: '', redirectTo: 'produits', pathMatch: 'full' },
  { path: 'produits', component: ProduitsListComponent },
  { path: 'produits/nouveau', component: ProduitFormComponent },
  { path: 'produits/:id/modifier', component: ProduitFormComponent },
];