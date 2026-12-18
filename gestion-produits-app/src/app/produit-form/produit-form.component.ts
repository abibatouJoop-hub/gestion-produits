import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { ProduitService } from '../services/produit.service';

@Component({
  selector: 'app-produit-form',
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <h2>{{ id ? 'Modifier le produit' : 'Nouveau produit' }}</h2>

    @if (erreur()) {
      <p class="erreur">{{ erreur() }}</p>
    }

    <form [formGroup]="form" (ngSubmit)="enregistrer()">
      <div>
        <label>Nom <input formControlName="nom" /></label>
        @if (form.controls.nom.invalid && form.controls.nom.touched) {
          <small class="erreur">Nom obligatoire (100 caractères max).</small>
        }
      </div>

      <div>
        <label>Description <textarea formControlName="description"></textarea></label>
      </div>

      <div>
        <label>Prix <input type="number" step="0.01" formControlName="prix" /></label>
        @if (form.controls.prix.invalid && form.controls.prix.touched) {
          <small class="erreur">Le prix doit être supérieur à 0.</small>
        }
      </div>

      <div>
        <label>Quantité <input type="number" formControlName="quantite" /></label>
        @if (form.controls.quantite.invalid && form.controls.quantite.touched) {
          <small class="erreur">La quantité doit être positive ou nulle.</small>
        }
      </div>

      <button type="submit" [disabled]="form.invalid">Enregistrer</button>
      <a routerLink="/produits">Annuler</a>
    </form>
  `,
  styles: `.erreur { color: #b00020; } div { margin-bottom: 12px; } label { display: block; }`,
})
export class ProduitFormComponent implements OnInit {
  private fb = inject(FormBuilder);
  private service = inject(ProduitService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);

  id: number | null = null;
  erreur = signal<string | null>(null);

  form = this.fb.nonNullable.group({
    nom: ['', [Validators.required, Validators.maxLength(100)]],
    description: [''],
    prix: [0, [Validators.required, Validators.min(0.01)]],
    quantite: [0, [Validators.required, Validators.min(0)]],
  });

  ngOnInit() {
    const idParam = this.route.snapshot.paramMap.get('id');
    if (idParam) {
      this.id = Number(idParam);
      this.service.getProduit(this.id).subscribe({
        next: p =>
          this.form.patchValue({
            nom: p.nom,
            description: p.description ?? '',
            prix: p.prix,
            quantite: p.quantite,
          }),
        error: () => this.erreur.set('Produit introuvable.'),
      });
    }
  }

  enregistrer() {
    if (this.form.invalid) return;

    const valeur = this.form.getRawValue();
    const requete$: Observable<unknown> = this.id
      ? this.service.update({ ...valeur, id: this.id })
      : this.service.create(valeur);

    requete$.subscribe({
      next: () => this.router.navigate(['/produits']),
      error: () => this.erreur.set("L'enregistrement a échoué."),
    });
  }
}