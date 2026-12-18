import { Component, OnInit, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Produit } from '../models/produit.model';
import { ProduitService } from '../services/produit.service';
import { AuthService } from '../services/auth.service';

@Component({
  selector: 'app-produits-list',
  imports: [RouterLink, DecimalPipe],
  template: `
    <h2>Produits</h2>
    <a routerLink="/produits/nouveau">+ Nouveau produit</a>

    @if (erreur()) {
      <p class="erreur">{{ erreur() }}</p>
    }

    <table>
      <thead>
        <tr><th>Nom</th><th>Prix</th><th>Quantité</th><th></th></tr>
      </thead>
      <tbody>
        @for (p of produits(); track p.id) {
          <tr>
            <td>{{ p.nom }}</td>
            <td>{{ p.prix | number: '1.2-2' }}</td>
            <td>{{ p.quantite }}</td>
            <td>
              <a [routerLink]="['/produits', p.id, 'modifier']">Modifier</a>
              @if (auth.isAdmin()) {
                <button (click)="supprimer(p.id!)">Supprimer</button>
              }
            </td>
          </tr>
        } @empty {
          <tr><td colspan="4">Aucun produit.</td></tr>
        }
      </tbody>
    </table>
  `,
  styles: `.erreur { color: #b00020; } td, th { padding: 4px 12px; text-align: left; }`,
})
export class ProduitsListComponent implements OnInit {
  private service = inject(ProduitService);
  auth = inject(AuthService);

  produits = signal<Produit[]>([]);
  erreur = signal<string | null>(null);

  ngOnInit() {
    this.charger();
  }

  charger() {
    this.service.getProduits().subscribe({
      next: data => this.produits.set(data),
      error: () => this.erreur.set("Impossible de joindre l'API."),
    });
  }

  supprimer(id: number) {
    if (!confirm('Supprimer ce produit ?')) return;
    this.service.delete(id).subscribe({
      next: () => this.charger(),
      error: () => this.erreur.set('La suppression a échoué.'),
    });
  }
}