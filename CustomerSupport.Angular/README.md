# Customer Support — Angular 21 (Feature-first architecture)

A standalone Angular 21 front-end for the existing **CustomerSupport.API** (.NET 10) project.
This version matches the supplied CustomerSupport.Mvc project in layout and feature workflows, including AI Assistance and ticket classification.

## Prerequisites

- Windows 10/11; VS Code or Visual Studio 2026 (Open Folder)
- Node.js version compatible with Angular 21 (for example Node.js 22.12+ or 24+)
- An accessible SQL Server-backed CustomerSupport.API, serving HTTPS, with CORS enabled for http://localhost:4200

## Run

1. Extract the archive and open `CustomerSupport.Angular` (the folder containing `package.json`).
2. Open `src/app/core/config/api.config.ts`, update `API_BASE_URL` for your Web API (one setting only).
3. Run `npm install` (important: the ZIP intentionally does **not** contain node_modules).
4. Run `npm start` or `npx ng serve --open`.
5. Browse `http://localhost:4200` and sign in using a backend account.

To verify locally: `npm run build` (requires Angular packages downloaded by npm).

> `@angular/build:dev-server` missing? Run `npm install --include=dev` in the folder containing this file. Don't launch `ng serve` before dependencies install successfully.

## Where code lives

```text
src/app/
├── app.component.ts / app.component.html       # shell and navigation
├── app.routes.ts / app.config.ts                # lazy routes and DI setup
├── core/
│   ├── config/api.config.ts                     # ONLY change API base URL here
│   ├── http/models/                             # ApiResponse<T>
│   ├── http/services/api-client.service.ts     # HTTP transport / error envelope
│   └── auth/
│       ├── models/auth.model.ts                 # login/register/session models
│       ├── services/auth.service.ts             # authentication state and token refresh
│       ├── guards/auth.guard.ts                 # permission checks
│       └── interceptors/auth.interceptor.ts     # Bearer token + retry logic
├── shared/
│   ├── components/                              # reusable notice/heading/empty-state
│   ├── models/                                  # pagination / search
│   └── utils/                                   # error and label utilities
└── features/
    ├── auth/pages/                             # login + customer registration
    ├── account/pages/                          # current account
    ├── dashboard/pages/                        # role-specific dashboard
    ├── tickets/models,services,pages/          # ticket workflows
    ├── products/models,services/               # product API
    ├── ticket-categories/models,services/      # category API
    ├── master-data/models,services/            # priorities, statuses
    ├── knowledge-base/models,services/         # articles
    ├── faqs/models,services/                   # FAQs
    ├── catalog/pages/                          # reusable product/category admin screens
    ├── content/pages/                          # reusable article/FAQ screens
    └── errors/pages/                           # 403 / 404 / 500
```

Every page component has its **own `.component.ts` and `.component.html`** file.
No custom CSS file is used. Layouts use Bootstrap 5.3.8 from CDN, Bootstrap utility classes, and Bootstrap Icons from CDN.
All routes are lazy loaded using `loadComponent`; Angular's `@if` / `@for` template control flow is used.

## Separation of responsibilities

- **Components**: UI state, forms, navigation and user interactions; no direct HttpClient requests.
- **Feature services**: endpoint paths, typed request/response contracts, and business-specific APIs.
- **Core HttpClient wrapper**: consistent API response envelope and download handling.
- **Models**: domain-specific response and request interfaces.
- **Auth service and guards**: centralized session state and page permissions; backend remains the security authority.
- **Reusable shared components**: headings, notices and empty states.

## Existing backend limitations

- There is no API for listing Support Executives, so the ticket assignment screen accepts a valid user ID.
- No API for editing the authenticated user's profile or password; Account page is read-only.
- Dashboards use existing ticket-list APIs, not a nonexistent dashboard/analytics endpoint.

## Security and deployment notes

This training implementation keeps tokens in **localStorage** to remain compatible with the existing
JSON access/refresh-token API; JavaScript-accessible storage is vulnerable to XSS and is not the preferred
production refresh-token architecture. For production, consider server-supported HttpOnly Secure cookie-based
refresh-token handling, a restrictive Content Security Policy, and a backend CORS allow-list.
Only the Web API determines real user permissions. The UI's guards are not a security boundary.

This ZIP contains source files but not `node_modules`, browser builds, or secrets.

## Updated professional interface

The October 2026 design revision provides a responsive dark workspace sidebar, mobile offcanvas navigation, account dropdown, cohesive page headings, dashboard summaries, modern forms, filter panels, readable data tables, prominent status badges, polished empty/error states, and a unified presentation of ticket conversations, history, and file attachments.

The existing backend API contracts are reused, including the ticket-classification endpoint from the MVC application. Two visually distinct layouts are used: a full-width authentication layout for public login/registration, and a navigation workspace for authenticated customers, support executives, and administrators.

Bootstrap CSS and Icons require internet access in the browser because they are loaded from CDNs. No custom stylesheets, Sass, Tailwind, Angular Material, or third-party component libraries are installed.

## MVC parity: October 30, 2026

Using the uploaded `CustomerSupport.Mvc(1).zip` as reference, the Angular source now includes:

- Matching Bootstrap dark header, role-specific sidebar, mobile offcanvas navigation, account dropdown and page spacing.
- Login, customer registration, Dashboard, My Tickets, Assigned Tickets, Ticket Management, Ticket Create and Ticket Details pages styled after MVC.
- Admin Products/Categories lists and edit forms; public/admin Knowledge Base and FAQ lists, details and editors, plus the deactivate action.
- Ticket Details comments oldest first; Ticket History and Assignment History newest first; assignment, status, attachments, comment entry, and classification.
- **AI Assistant**: eight-field structured analysis, validated category/priority suggestions, optional Knowledge Base article, customer reply draft, internal note draft, staff editing and explicit reviewed-save workflow.
- **Apply Suggestions**: preselect active category/priority IDs on Ticket Details and save explicitly through `PUT api/tickets/{id}/classification`. No AI-generated update is automatically persisted.
- Role guards on the AI page and staff-only management.
- Persistent browser storage for Angular token pairs with automatic refresh on 401 and logout on unrecoverable authentication.

**Backend configuration:** The default Web API URL is `https://localhost:7158`, matching the attached MVC `appsettings.json`. Change only `src/app/core/config/api.config.ts` if your actual API runs on a different HTTPS port. The backend must allow `http://localhost:4200` in its CORS policy.

**Validation:** The Angular 21 compiler (`ngc -p tsconfig.app.json --noEmit`) and the structural checks both passed. A full `ng build` could not run in this Linux environment because the uploaded `node_modules` came from Windows and contain Windows-only esbuild binaries; network access was unavailable to install the Linux binary. The ZIP intentionally omits `node_modules`; use `npm install` on your Windows machine before `npm run build`.

**Note:** Bootstrap's final appearance also depends on the same fonts, browser sizing, and content values as your MVC app. Matching structure and styling do not imply screenshot-level pixel equality in every viewport.

## November 2026 update: Chapter 5.1 + 5.2 AI Conversations (normal + streaming)

This version now includes **AI Conversations** and **AI Memory** in the Resources menu for authenticated users.
The attached source archive previously did not contain the Chapter 5.1 conversation feature, so both the normal chat workflow and the new SSE streaming workflow have been added. They share the same conversation history in SQL Server. The original Ticket AI Assistant remains untouched.

See [CHAPTER_5_2_ANGULAR_STREAMING_README.md](CHAPTER_5_2_ANGULAR_STREAMING_README.md) for files changed, required API endpoints, `fetch` / JWT streaming behavior, step-by-step testing, and run instructions.

**API requirement:** Run the separate ASP.NET Core `AIConversationStreamingController` with
`POST /api/ai/conversations/{conversationId}/stream` returning custom SSE events
`started`, `text-chunk`, `completed`, and `error`. Continue using the existing non-streaming
conversation endpoints. Ensure the API allows the Angular dev server's origin via CORS.

**Local validation:** Angular compiler (`ngc -p tsconfig.app.json --noEmit`) and
`npm run verify:structure` passed. The full build requires `npm install` on the target
machine because the uploaded original `node_modules` contained Windows-only native binaries.
