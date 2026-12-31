import { Component } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterLink, RouterOutlet],
  template: `
    <header class="navbar bg-success" data-bs-theme="dark">
      <div class="container-xl">
        <a class="navbar-brand fw-bold" routerLink="/">Pizza Order Builder</a>
      </div>
    </header>
    <main class="container-xl py-4">
      <router-outlet />
    </main>
  `,
})
export class App {}
