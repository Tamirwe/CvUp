# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

React 18 + TypeScript SPA (Vite, MUI 5, MobX) for CvUp, a recruiting / CV-management tool. The backend is the .NET solution in the sibling folder `../CvUpSolution` (API project `CvUpAPI`). The README is the stale Create React App boilerplate; the project now builds with Vite.

## Commands

- `npm run dev` (or `npm start`) — dev server on **port 3030** (`strictPort`; it fails instead of moving ports, because the origin is part of the localStorage key holding the session).
- `npm run build` — `tsc` type-check, then `vite build` into `build/`.
- `npm run preview` — serves the build on port 3031 (the port allowed by the API's CORS; vite's default 4173 is not).
- `npm run lint` — ESLint (mobx + react-hooks plugins only) over `src`.
- `npx tsc` — type-check only.
- `npm run build:deploy` — builds, then copies `build/` to `C:\inetpub\wwwroot\CvUpUI` (IIS; see `public/web.config`).

There is no working test runner: `src/App.test.tsx` and `setupTests.ts` are CRA leftovers and no `test` script or vitest/jest config exists.

### API target

The dev server proxies `/api` to `VITE_API_TARGET` from `.env.local` (default `http://localhost:7218`). All API calls use the relative base `/api/`.

## Architecture

**Flow:** component → `useStore()` → MobX store → `store/api/*Api` → axios instance → `/api/<Controller>/<Action>`.

- **Stores** (`src/store`): `RootStore` builds one instance of each domain store (auth, general, positions, customers/contacts, folders, cands, schedule interview, contract templates), and each gets a reference back to the root so stores can call one another. Stores use `makeAutoObservable` and usually keep private fields behind get/set accessors. `RootStore` is created once in `App.tsx` and provided through `services/StoreProvider.tsx`; components read it with `Hooks/useStore.tsx` and are wrapped in `observer` from `mobx-react`.
- **API classes** (`src/store/api`): each extends `BaseApi` and wraps every call in `apiWrapper2`, which never throws. It resolves to `ResponseModel<T>` `{ data, isSuccess, errorData, status }`, so callers check `isSuccess` and do not use try/catch. (`apiWrapper` is the older variant.)
- **Auth** (`services/AxiosService.ts`): JWT and refresh token live in localStorage (`jwt`, `refreshToken`). On a 401 the interceptor refreshes once and retries. The refresh token is single use and rotated by the server, so concurrent 401s share one pending refresh. Tokens are cleared only when the server refuses them, not on network failure. `CvsDashboardLayout` also polls `getIsAuthorized` and shows a "session expired" dialog only after repeated 401/403 responses.
- **Dialogs are store-driven:** `GeneralStore` holds the open/closed flags for nearly every app dialog. `CvsDashboardLayout` mounts all of them once, and components open a dialog by setting a store flag instead of rendering it locally. `generalStore.alertConfirmDialog(type, title, message)` returns a Promise<boolean> for confirm prompts.
- **Routing** (`Router.tsx`): the authenticated routes sit under `AuthRoutes` (`authStore.isLoggedIn`) and the lazy-loaded `CvsDashboardLayout`. Pages and the dashboard layout are lazy on purpose, to keep the pdf viewer, Quill editor and charts out of the login bundle. Do not add `manualChunks` in `vite.config.ts`: it pulls lazy chunks back into the initial load (see the comments there).
- **Mobile vs browser:** `react-device-detect` (`isMobile`, `BrowserView`/`MobileView`) switches between `CvsDashboardBrowserLayout` and `CvsDashboardMobileLayout`, and components use `isMobile` for small sizing changes.
- **Models:** shared interfaces live in `models/GeneralModels.ts`, and enums (`CrudTypesEnum`, `TabsCandsEnum`, `EmailTypeEnum`, `AlertConfirmDialogEnum`, …) in `models/GeneralEnums.ts`.
- **Styling:** MUI theme in `src/themes` (`ThemeCustomization`), plus SCSS modules (`*.module.scss`) next to their components and global SCSS in `src/styles`.

## Conventions

- `tsconfig` sets `useDefineForClassFields: false`, which affects how MobX store class fields are set up. Leave it unchanged unless you have tested the stores without it.
- ESLint turns off `mobx/missing-observer`, so remember to wrap components that read store state in `observer`.
