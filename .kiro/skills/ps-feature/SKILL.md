---
name: ps-feature
description: Add or modify an Angular feature in the PriceSense frontend. Use for new pages, routes, feature APIs, or UI components. Enforces the core/shared/features boundaries, signal patterns, the four-colour design system, and the build gate.
metadata:
  version: "1.0.0"
---

# PriceSense — Add a frontend feature

Target: `Frontend/pricesense-web/src/app/`. Reference: `Docs/PriceSense_Development_Plan.md` §5, §6, §8.

Task: $ARGUMENTS

## Procedure

1. **Decide which root owns it.** Getting this wrong is the expensive mistake:

   | Goes in | If |
   |---|---|
   | `features/{name}/` | it is a page, a feature API, a feature model, or a component only this feature uses |
   | `shared/` | it is presentational, has zero HTTP and zero business rules, and a **second** feature already needs it |
   | `core/` | it is interceptors, guards, the auth store, the layout shell, or app-wide config |

   Do not promote something to `shared/` in anticipation of a second consumer. Wait for it.

2. **Create the feature flat.** A feature is a folder of files, not folders:

   ```
   features/explorer/
     explorer.routes.ts      exports EXPLORER_ROUTES
     explorer.model.ts       types and API contracts
     explorer-api.ts         HttpClient calls, nothing else
     explorer-page.ts/.html  the routed page
   ```

   Split into `data/`, `pages/`, `ui/` only once the flat list passes roughly 8 files.

3. **Route lazily** from `app.routes.ts` with `loadChildren`, and let the feature own every path
   beneath its prefix. Add `canActivate: [authGuard]` if the page performs writes.

4. **API service**: named `{Name}Api`, `@Injectable({ providedIn: 'root' })`, `inject(HttpClient)`.
   Relative URLs only — `apiInterceptor` prepends the base URL. No `try/catch`, no user-facing
   strings, no `alert`. Return typed data and let the component own presentation.

5. **Component**:
   - `ChangeDetectionStrategy.OnPush`, always.
   - `inject()` for dependencies; `input()` / `output()` as `readonly`; `protected` for members only
     the template reads.
   - Angular members grouped at the top, before methods.
   - Derived values are `computed()`. Never call a method from the template for a derived value.
   - Reads use `httpResource` and follow signals; guard `value()` with `hasValue()`.
   - Mutations use `HttpClient` with an explicit `subscribe`.
   - Handlers named for the action (`applyFilters()`), not the event (`onClick()`).

6. **Template**: `@if` / `@for` / `@switch`; `track` is mandatory with a stable id, never `$index`.
   `[class.x]` not `ngClass`. Interactive elements are `<button type="button">`. Errors carry
   `role="alert"`.

7. **Implement all four states in every data panel** — this is not optional polish, it is most of
   what makes the app look finished:
   - loading — skeleton blocks matching the final layout, never a spinner over stale numbers;
   - empty — states what to do next;
   - error — `role="alert"`, plain language, no stack detail;
   - **insufficient data** — the API returns this for gated analytics. Say what is missing and how
     many observations are needed. Never render a blank chart or a zero.

8. **Design compliance** — check each before finishing:
   - Only the four token colours. `--ps-rise` / `--ps-fall` appear on numbers only, never on
     buttons, banners, or borders.
   - `tabular-nums` on every figure.
   - Surfaces: white, 1px `--ps-ink-200`, 8px radius, no shadow.
   - No emoji. Icons are inline SVG from the shared set.
   - Charts: horizontal gridlines only, no axis lines, no gradient fill, no legend for one series.
   - Visible focus ring; 4.5:1 contrast; direction shown by colour **plus** a sign or arrow.
   - A price is always rendered with its unit and its period.

9. **Test**: `{name}.spec.ts` beside the code.

10. **Verify**: `ng build` from `Frontend/pricesense-web/`. Fix every error before reporting.

## Reject these

- Importing one feature from another. Use `core/`, the router, or the API.
- Root-level `components/`, `services/`, `models/`, `guards/` folders.
- `shared/` importing from `features/` or `core/` — `shared/` is a leaf.
- A hardcoded `http://localhost:...` in any service.
- `environment` imported outside `core/`.
- `localStorage` read from a component.
- Subscribing in a template, or a method call for a derived value.
- Reaching for NgRx, a facade layer, or a `BaseComponent`.
- A raw hex colour in a template or stylesheet.
