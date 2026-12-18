import { Injectable, computed, signal } from '@angular/core';
import Keycloak from 'keycloak-js';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private keycloak = new Keycloak({
    url: 'http://localhost:8080',
    realm: 'gestion',
    clientId: 'gestion-web',
  });

  // Contenu décodé de l'access token (preferred_username, realm_access.roles...)
  private profile = signal<any>(null);

  isLoggedIn = computed(() => this.profile() !== null);
  username = computed<string | null>(() => this.profile()?.preferred_username ?? null);
  isAdmin = computed(() => (this.profile()?.realm_access?.roles ?? []).includes('admin'));

  // Appelée au démarrage de l'application : redirige vers Keycloak si non connecté
  async init(): Promise<void> {
    const authenticated = await this.keycloak.init({
      onLoad: 'login-required',
      pkceMethod: 'S256',
      checkLoginIframe: false,
    });
    if (authenticated) this.profile.set(this.keycloak.tokenParsed ?? null);
  }

  // Renouvelle le jeton s'il expire dans moins de 30 s, puis le renvoie
  async getToken(): Promise<string | null> {
    try {
      await this.keycloak.updateToken(30);
    } catch {
      await this.keycloak.login();
      return null;
    }
    this.profile.set(this.keycloak.tokenParsed ?? null);
    return this.keycloak.token ?? null;
  }

  logout() {
    this.keycloak.logout({ redirectUri: window.location.origin });
  }
}