# Verification record

## Default ControlGroup motion, stretching and action icons — 2026-11-30

ControlGroup is now a templated control with a managed logical Children collection and an internal layout host. Live collection/visibility changes and declarative ControlGroupPresenter states share GroupMotion; ControlGroupTransition remains a compatibility façade. Motion defaults to 300 ms cubic, with child key/mode/timing overrides. Removed visuals are immediately shielded from input/automation, with focus moved to a survivor. Native animation precedence preserves Auto/base dimensions and bindings; reset/unload restores temporary clips, corners and transforms. IsStretch now defaults to true and allocation respects fixed base dimensions and Min/Max constraints. FoodHub declares Compact/Editing action groups, centers native cart/edit/check icons with labels, stretches Add/Edit/Confirm, and leaves Cancel content-sized. Native NumberBox placement states retain ownership inside NumberField.

Verification: x64 unpackaged solution compilation passed with zero warnings/errors. The complete suite passed with process exit 0: **121 total, 116 passed, zero failed, five environment-dependent skips**. The existing suite and three new dispatcher tests exercise live add/remove/clear/replace/reorder/visibility changes, immediate removal shields/focus, rapid supersession, declarative keys/state selection, Fade/None/default Morph policies, duration/delay configuration, queued Reset and cancellation, clip/Auto restoration, default stretching, fixed width bindings, simultaneous Min/Max allocation, RTL/vertical geometry, natural measurement, and native unload/reload. Existing NumberField/template and basket/filter regressions remain included. Native testing exposed and corrected animation-stop visibility callbacks being interpreted as new edits. The native initial layout/unload events must settle before asserting lifecycle behavior; a dispatcher turn alone does not guarantee them.

Observed through the computer-use skill in the directly launched new unpackaged dark-theme executable: full-width Add with centered cart icon/text; expansion to full-width Confirm/check plus Auto-sized Cancel; no clear button in the quantity input; plus stepping to one; Confirm updating the basket to one item / LKR 1,500.00; compact Edit quantity with its pencil icon; reopening and Cancel preserving that basket; no accidental item navigation. Closed the verification instance. These endpoint observations do not establish a frame-by-frame comparison with the supplied recording.

Unperformed manual checks: light/high-contrast themes, system text scaling, screen-reader announcements, complete keyboard traversal, actual disabled-system-animation toggling, repeated resize stress, rapid navigation/recycling during motion, and zero-removal through the GUI in this follow-up. Zero-removal and basket semantics remain covered by existing regressions. Four isolated SQL checks require FOODHUB_TEST_CONNECTION_STRING and the package LocalFolder check requires package identity; these remain environment-dependent skips. No database, dependency, Labs pin, artwork or unrelated MenuPage change was made. The local code-only Graphify snapshot was refreshed and remains ignored.


## Connected action groups and trailing fold/unfold — 2026-11-30

The compact Add/Edit action is a one-child ControlGroup and retains its native standalone appearance. TransitionHelper now matches complete action groups, with scaling/helper clipping disabled for that pair. Dhara's reusable ControlGroupTransition changes the shared prefix's dimensions/corners while trailing children grow their layout extent and clip from that edge. Reverse motion folds trailing children back in. The existing quantity-region entrance and card-height animation share the 300 ms duration. Recycling/navigation/cancellation stop the helper and restore temporary sizes/corners/clips; system-disabled motion and zero duration retain natural geometry immediately.

Checked: x64 unpackaged solution build passed with zero warnings/errors. Full suite: 118 total, 113 passed, 5 environment-dependent skips, process exit 0. The new dispatcher test confirms intermediate shared-button/trailing-button sizes while motion is in progress, forward/reverse completion, clip/size restoration, Reset interruption and zero-duration behavior. Existing layout checks now use real XamlRoots and tolerate physical-pixel rounding, avoiding order-dependent zero measurements after another test closes a window. Loaded button styles revealed that IsStretch must also override main-axis alignment; ControlGroup now restores that alignment along with its other temporary values.

Reviewed the supplied recording in the installed player as a visual reference. In the directly launched new dark-theme application, checked repeated opening and grouped Cancel, correct one-button/expanded-group end states, unchanged empty-basket total, and no accidental item-details navigation. Native test assertions establish intermediate animation geometry; these GUI snapshots do not constitute a frame-by-frame timing comparison. Closed the player; left the app preview open after detecting manual input in it. Remaining checks: frame-by-frame visual comparison, high contrast/light theme, text scaling, RTL/vertical transitions, multiple trailing controls, actual system-disabled motion, and navigation/recycling during the running fold. No SQL data or contracts changed. Earlier staged work was preserved.

## Shared input focus borders and grouped quantity actions — 2026-11-30

ControlGroup now gives neighboring buttons text-input border treatment only while it contains a visible TextBox or NumberBox. Native focus state on that input (including NumberBox's inner controls) selects the shared accent underline; native hover/pressed border resources are scoped to those buttons. Removing the input or unloading restores their original border properties and local resources. Action-only groups keep standard button styles. NumberField uses larger Add/Remove SymbolIcons, and QuantityEditor joins Confirm/Cancel while preserving their TransitionHelper identifiers and click behavior.

Checked: x64 unpackaged solution build passed with zero warnings/errors. The full suite passed with exit 0: 117 total, 112 passed, 5 skipped (four isolated SQL checks and one packaged-storage check). Added focus/blur, button-only isolation, input removal, custom border/resource restoration, and icon assertions. Brush comparisons use colors rather than WinRT wrapper identity. Resource snapshots enumerate local entries because ContainsKey also resolves inherited theme resources. git diff --check passed.

Observed in the directly launched new unpackaged dark-theme app using computer use: larger plus/minus icons, a continuous accent bottom border including the disabled minus button at zero, joined Confirm/Cancel without the old gap, and no clear button. Keyboard Tab from the input restored its neighbors' normal borders and gave Confirm its standard focus ring. Clicking grouped Cancel reversed the editor without adding an item or navigating away. Closed the verification instance afterward. Light/high-contrast, system text scaling, and screen-reader checks remain unperformed for this follow-up.

## Dhara grouped controls and NumberField — 2026-11-30

Added ControlGroup and NumberField in Dhara and replaced FoodHub's shared quantity row. The numeric TextBox template omits DeleteButton, its visual states and its column; native NumberBox still owns numeric behavior. Templates include the upstream MIT notice. No packages, schema, SQL contracts, seeded rows or supplied artwork changed. Existing MenuPage XAML edits were preserved.

Automated checks: x64 solution builds in unpackaged and default packaged configurations passed with zero warnings/errors. The unpackaged full suite passed: 116 total, 111 passed, 5 skipped, process exit 0. Three new dispatcher tests cover mixed-control corners/seams, finite stretch sizing, vertical/RTL/visibility changes, binding and alignment restoration, native template discovery, stepper automation, bounds/disabled behavior, empty values, decimal formatting, invalid input, expressions, two-way value binding, all placement modes, no clear-button column, and template reapplication. Four SQL tests require an isolated test connection and one storage check requires a packaged run; neither was substituted with FoodHub_Dev. Added fatal native-error logging to the test host because deferred XAML failures must remain visible after a test returns.

Runtime findings fixed during verification: inherited NumberBox resource lookup required an explicit Dhara style URI; native private stepper styles needed to accompany the adapted template; retained old input parts required releasing their single-parent InputScope before reapplication. Group-owned template-child radii now come only from ControlGroup, avoiding competing TemplateBindings during unload. The local code-only graph was refreshed.

Observed through the computer-use skill in the newly built unpackaged dark-theme app: menu editor expansion, centered numeric text without a clear icon/gap, mouse increment, keyboard decrement, Confirm updating the shared basket to 1 item / LKR 1,500.00, Cancel discarding a zero draft while retaining that basket, and Confirm zero restoring 0 items / LKR 0.00. Repeated opening/closing of the editor worked without a navigation click. The registered AppX instance was older; the verification instance was launched directly from the new output and closed afterward.

After aligning the stock transparent stepper brushes with native TextControl surface/border resources, the final unpackaged solution build again passed with zero warnings/errors and the full suite again passed (111 passed, 5 skipped, exit 0). Reopened that final executable and visually checked the joined inline field, centered value and absence of a clear button, then closed the verification instance.

Remaining manual checks: light/high-contrast appearance, actual system text scaling, screen-reader announcements, held-repeat buttons, full keyboard tab/focus traversal, resize and mixed horizontal/vertical examples, details/Basket editing, scrolling/recycling an expanded editor, disabled system animations, and fresh MSIX deployment. Automated native-control checks do not establish those visual/runtime results. Full-repository diff checking reports pre-existing trailing whitespace in the preserved MenuPage edits; changed files for this slice were checked separately.

## Custom green basket button — 2026-11-27

Added BasketSummaryButton to the Menu header, composing the unchanged green-button.png and shopping-basket.svg assets. Count and total appear on two live lines in the green bar, with the SVG centered in the white circle. The native Button retains activation/focus support, a complete accessible name and tooltip; decorative children use Raw automation visibility. The header can reflow, and caption-driven sizing preserves the artwork proportions for longer labels. High contrast uses native styling and system colors. The SVG is explicitly included in packaged/unpackaged content.

Observed in the unpackaged dark-theme app: correct transparent artwork/icon alignment, “0 items / LKR 0.00”, “1 item / LKR 1,500.00”, and “2 items / LKR 2,450.00” after adding the fictional meals. Clicking the custom control opened Basket with the same contents. An initial desktop-only initialization failure was traced to AccessibilitySettings.HighContrastChanged; replacing that event with UISettings.ColorValuesChanged resolved it. Temporary diagnostic code/output was removed afterward.

Checked: x64 unpackaged application build passed with zero warnings/errors and both assets were present in output. The final default packaged x64 application build also passed with zero warnings/errors. git diff --check passed and the local code-only graph was refreshed. No tests were added for this reversible presentation change; no account/database/order data or supplied artwork was changed. Remaining manual checks: actual high-contrast toggling, light theme, keyboard focus/activation and screen-reader announcement, narrow-window reflow, increased system text scaling/long totals, and fresh MSIX deployment.


## Compact menu and staggered cards — 2026-11-27

Replaced the menu's fixed 480-pixel UniformGridLayout cells and ItemContainer surfaces with ItemsRepeater/ScrollViewer and Toolkit StaggeredLayout (Primitives pinned to 8.2.251219). The title and toolbar stay fixed; sort is a checked MenuFlyout, Available only is a Filter AppBarToggleButton, and category chips float over the viewport. Their measured wrapped height determines a scroll-content inset, rather than reducing the viewport. Individual chips use opaque themed surfaces so food images behind them cannot erase label contrast; spaces between chips remain transparent.

QuantityEditor now pairs Add/Edit with Confirm using TransitionHelper IDs, independently animates quantity/cancel controls, and animates its natural height over 300 ms. The menu owns one expanded card and cancels the previous draft before another opens. Recycled/navigation-away views stop motion, release callbacks and restore natural height. Composition Offset animations smooth layout repositioning; disabled Windows motion uses immediate state changes. Live motion-change observation is guarded for Windows versions supporting the event.

Observed manual checks in the unpackaged dark-theme app: the first row clears the floating chips at offset zero, cards scroll behind chips up to the toolbar, no fixed-height blank item/row surfaces remain, expanding one card leaves its neighbor compact and moves following cards, switching editors cancels the old draft, plus/Confirm updates the basket and collapses the card, Drinks selects the correct two meals, Available only removes the unavailable iced tea, ascending-price sorting starts at 400 then 550, and item-details navigation/return preserves availability/sort preferences and the scroll position. The final opaque chip surfaces were rechecked while pale food artwork scrolled underneath, with selected-state and label contrast retained. Native layout verification exposed stale cards after projection replacement; an observable source, explicit prepared-card rebinding and a fresh StaggeredLayout context now reset its cached index/element state correctly. Busy-state-only changes do not replace the item source or discard drafts.

Checked: unpackaged application and test builds passed with zero warnings/errors. Existing regressions: **108 passed, zero failed, five skipped (113 total)**, including basket/filter and placement/session tests. The four SQL scenarios were intentionally not configured for this presentation-only change; the other skip requires package identity. The final x64 default packaged solution build also passed with zero warnings/errors. git diff --check passed; local code-only Graphify output was refreshed and remains ignored. Temporary diagnostic instrumentation and its output were removed. No database/schema/account changes were made. Existing user XAML comments/formatting were retained where the planned controls remained; the user-provided new UI assets were left untouched.

Remaining manual checks: successful narrow-window resizing/overflow and wrapped-token inset, text scaling, full keyboard/screen-reader traversal, light/high-contrast themes, disabled-motion toggling on a real system, explicit Cancel-button/zero-removal UI input, long-menu recycling stress, and fresh MSIX deployment. The provided video was reviewed as a morph reference; screenshot endpoint checks do not establish frame-perfect equivalence to it.


## Empty development menu — 2026-11-27

Confirmed localhost/FoodHub_Dev contained zero categories and zero menu items. Explicitly applied the new scripts/Seed-Menu.sql, which adds only missing fictional categories/items and leaves existing menu edits and customer data intact. Ran it twice: the result remained three categories, five meals, four available. Account/customer/order counts remained 1/1/0. No reset, migration, account creation or order seeding was performed. The application empty message now distinguishes a menu with no data from filters with no matches. README and database setup explain the repeatable menu-only command. The x64 unpackaged application build passed with zero warnings/errors; git diff --check passed and the local code-only graph was refreshed. The user's application was no longer running at the final window check, so the populated screen was not rechecked in this follow-up.


## Menu, basket and ordering journey — 2026-11-27

Implemented public category/search/sort browsing, virtualized meal cards, staged quantity editing with Toolkit Labs transitions, connected item-image navigation, shared in-memory basket totals/badges, owned checkout, confirmation/receipts, active/past order cards, and explicitly simulated delivery/cancellation. The existing schema and SQL procedure contracts are unchanged. Added fictional local SVG food illustrations and missing-image fallback. Replaced placeholder comments because those views now implement the actual customer workflow; existing scaffold/provenance headers remain intact.

Checks performed:

- x64 Debug solution build (default packaged configuration) and unpackaged application/test builds passed with zero warnings/errors. Final unpackaged regression run: **112 passed, zero failed, one skipped (113 total)**, including all four SQL integration scenarios. The skip requires actual package identity for the native package LocalFolder check.
- Real SQL integration ran against uniquely named disposable FoodHub_Test databases on localhost, never FoodHub_Dev. It covered session ownership, wrong-owner addresses/receipts/status writes, invalid/empty/unavailable baskets without partial orders, authoritative prices, immutable receipt snapshots after profile/address/menu/store edits, allowed/invalid/terminal transitions and competing requests without duplicate events. Existing account and schema integration tests also passed.
- Logic/dispatcher tests cover basket quantity replacement/removal/ranges/totals, guest sign-in and account departure, price/availability reconciliation, combined filters/sorting, late session results, shared in-flight placement, retained confirmed identities and uncertain outcomes requiring explicit history reconciliation. A regression also verifies account replacement before queued dispatch cannot submit old items as the new customer.
- Manual dark-theme guest UI smoke check used a separate generated database seeded only with fictional menu rows. Verified bundled artwork, populated cards/category tokens, editor expansion, plus/Confirm without accidental item navigation, basket badge and LKR 1250 + 250 = 1500 totals, item navigation and returning with the menu scroll position retained. An empty database also showed the menu empty state. The strong selected-card background seen during the check was replaced with a neutral surface and accent outline to keep price text readable.
- The temporary UI database was removed and build-output configuration restored. No development database reset/seed, account changes, remembered-session edits, host JSON source edits or schema migration were performed. The optional seed script now references the bundled SVG paths and remains explicitly invoked/non-idempotent.
- git diff --check passed. Local code-only Graphify extraction was refreshed without cloud calls; generated output remains ignored.

Not manually exercised: the signed-in GUI checkout/confirmation/tracking/cancellation journey and restart/history, cancel/zero editing and boundary input through the UI, animation timing/reduced-motion behavior, image failure paths, outages/uncertain-write GUI recovery, narrow windows, full keyboard/screen-reader use, high text scaling/high contrast, light theme and fresh MSIX deployment. SQL and dispatcher checks are not a claim that these GUI journeys were exercised. The SQL contract has no idempotency key: an uncertain write is never automatically retried, and a deliberate retry can duplicate an order if the original committed.


## Startup error ContentDialog — 2026-11-26

Replaced the plain TextBlock error window in App.OnLaunched with a native ContentDialog titled “FoodHub could not start” and a Close button. The bootstrap-failure path cannot construct the service-dependent main window, so a minimal window supplies the required loaded XamlRoot. Dialog dismissal closes this host; title-bar closure releases pending waits and exits. The existing safe error text and category-only tracing are preserved. Recoverable startup feedback and hosted shutdown behavior are unchanged.

Checked: x64 Debug application build passed with zero warnings/errors after restoring the missing x64 assets with network access. git diff --check passed, and local code-only Graphify extraction was refreshed. The bootstrap-failure dialog, keyboard dismissal and title-bar closure were not manually exercised; compilation does not verify these runtime paths.

## Settings feedback severity — 2026-11-26

Database connection checks now return a typed success/warning/error outcome with safe feedback. Settings binds its database InfoBar severity to the view model: successful checks/saves/resets use Success, missing migrations/schema use Warning, and configuration/connection/save failures use Error. Cancellation, authentication guidance and the restart reminder use Informational. Native WinUI supplies severity colours and distinct icons. A load error is retained instead of being overwritten by authentication guidance.

Checked: x64 Debug application and unpackaged test builds passed with zero warnings/errors. All 21 DatabaseConfigurationTests passed, including save/failure/recovery severity, initial error versus guidance, and a bounded unavailable-endpoint check. SQL integration assertions now check missing-migration Warning and ready-schema Success outcomes, but those SQL scenarios were not run for this change. No manual WinUI appearance/accessibility check was performed. git diff --check passed; local code-only Graphify extraction was refreshed without cloud calls.

## Local storage path label — 2026-11-26

Replaced the Development settings path text box with a wrapping, selectable TextBlock under the Local storage label. The path is informational and cannot be changed through the GUI; the existing folder-opening command is preserved.

Checked: x64 Debug application build passed with zero warnings/errors, and git diff --check passed. No manual WinUI layout or accessibility check was performed for this change.

## PowerShell database automation — 2026-11-26

Replaced FoodHub.Database with scripts/Invoke-Database.ps1 and a small Core design-time factory. Core generates runtime configuration and copies managed dependencies so EF can host it directly. Removed the console project from the solution and deleted its maintained sources, including native activation-context P/Invokes and the resource-directory workaround. Their comments described behavior that is no longer needed; the new script help and factory XML documentation explain the replacement. Existing context scaffold headers, migrations, SQL and runtime settings policy are unchanged.

Automation uses explicit Windows-authentication server/database parameters (localhost/FoodHub_Dev defaults), independently of appsettings, build-profile environment selection and native runtime preferences. The pinned .config/dotnet-tools.json replaces the undocumented local-tool installation path for new setup. Reset is guarded in both script and factory, supports WhatIf, and stops on a failed drop before migration. No application startup reset/migration was added.

Checked:

- Core builds with zero warnings/errors; EF context discovery works directly against Core without native Windows runtime activation or opening SQL.
- Real Info and idempotent Script actions passed. SQL export contains the maintained schema/procedure/migration-history definitions and was not executed. Real Reset was tested only with WhatIf; no database was dropped, migrated or seeded.
- scripts/Test-DatabaseAutomation.ps1 passed in a fresh PowerShell process using a scoped fake dotnet command: WhatIf and invalid targets run no native commands, Reset orders drop before update with matching guarded arguments, failures stop later steps and restore the caller's working directory, and values containing spaces/semicolons remain single arguments.
- Final unpackaged x64 test build and application build passed with zero warnings/errors. **95 passed, zero failed, four skipped (99 total)**. Skips remain the actual package LocalPath test and three SQL integration cases without FOODHUB_TEST_CONNECTION_STRING. New factory tests cover explicit defaults, argument quoting, reset rejection and invalid/repeated options. The application customer journey was not rerun for this tooling change.
- EF database drop --dry-run confirmed only localhost/FoodHub_Dev would be targeted. The script's actual build-plus-Info path also worked when invoked from the docs directory. Local code-only Graphify extraction was refreshed (1319 nodes/3013 edges); generated output remains ignored.



## Reusable Dhara build targets — 2026-11-26

Moved the appsettings build/publish rules from repository Directory.Build.targets into Dhara's buildTransitive/Dhara.Extensions.WinUI.targets. Project-name conditions and FoodHub source paths were removed from the reusable file. Executables explicitly import it while using local project references; the database project alone selects FoodHub as its shared source directory. Pack metadata reserves the standard future NuGet buildTransitive asset. No NuGet publication or runtime settings changes were performed.

Verified with standalone SDK projects whose names are unrelated to FoodHub: Debug/Release/Staging copy the correct files to reused build and publish directories; stale profiles are removed, including a missing current-profile source. Relative shared paths containing spaces work, broad Content globs do not leak other profiles, and libraries/explicit opt-out leave unmanaged files alone. These checks use ordinary build/publish targets, not runtime configuration mocks. The database executable and unpackaged x64 app builds passed with zero warnings/errors. Runtime tests/SQL/manual customer journeys were not rerun for this MSBuild-only change.


## Read-only host configuration and native runtime settings — 2026-11-26

This section supersedes the configuration/storage ownership and paths in earlier entries. Dhara now owns the shared ApplicationConfiguration/ApplicationEnvironment, LocalSettingsStore, LocalStorageService and native ApplicationDataContext. FoodHub owns bundled appsettings source files; the database executable links them. Host JSON is read-only and separate from runtime preferences; no legacy files or settings are imported. Core and administration tools now target Windows through Dhara.

Checked:

- Final unpackaged x64 test build: zero warnings/errors. **93 passed, zero failed, four skipped (97 total)**. Skips: actual package LocalPath check and three SQL integration cases without FOODHUB_TEST_CONNECTION_STRING. No database migration/reset or SQL integration run was performed for this change.
- Tests cover host file precedence and immutability, build metadata/environment-variable isolation, local overrides outside IConfiguration, optional real file watching with immutable database snapshots, settings repair/access failures, token-reset retry sequencing, failed/cancelled writes, concurrent grouped updates and appearance state. Existing hosted-window/dispatcher/lifecycle tests continue to pass.
- Six native LocalSettings tests use uniquely named child containers, deleting only those test containers afterward. Values survive reopening; typed values/arrays round-trip, unrelated values survive updates/removal, cancellation preserves previous groups, invalid formats require explicit repair and unsupported group objects cannot overwrite committed data. No FoodHub RuntimeSettings values were modified by tests.
- Windows App SDK containers reject the older Windows.Storage.ApplicationDataCompositeValue. Related values therefore use a typed string envelope committed by a single native assignment; no JSON settings file is involved. Native quotas and per-process-only write coordination are documented in Dhara's guide.
- Debug database executable build and EF `dbcontext info --project FoodHub.Core --startup-project FoodHub.Database --no-build --configuration Debug` passed. EF resolved SQL Server/localhost/FoodHub_Dev without opening SQL or constructing XAML. A temporary direct-executable settings-only probe also passed and was removed. The factory scopes native manifest activation/resource lookup and restores EF's current directory/runtime environment variables afterward.
- App Debug (default packaged build path and unpackaged), Release and custom Staging x64 builds passed with zero warnings/errors. Output inspection found base plus Development JSON in Debug app/tool outputs and only base JSON in Release/Staging. This verifies compilation/output selection, not fresh MSIX deployment.
- Dhara generates XML documentation; builds report no documentation warnings. Existing comments and provenance headers are preserved. The old database-owned configuration/path classes and file-backed settings writer were replaced by the reusable shared implementations; FoodHub retains feature-specific fallback, theme, database and protected-session policy.

The local code-only Graphify graph was refreshed (1324 nodes/3032 edges) without cloud extraction; generated output remains ignored.

Remaining manual verification: fresh MSIX deployment and actual packaged native settings persistence, the complete account/customer journey, and database Save/Reset with remembered sign-in across real application restarts. Unpackaged native storage and generic window lifecycle tests do not claim these full journeys. No NuGet publication was performed.


## Dhara WinUI infrastructure extraction — 2026-11-25

This section supersedes earlier Core-owned host-builder/window-helper implementations. General WinUI hosting now lives in Dhara.Extensions.WinUI.Hosting, independently of FoodHub. Core retains portable configuration/storage and service registration; the full Hosting package is referenced by Dhara while Core references Hosting.Abstractions and Configuration.Json. No schema changes, settings migrations or NuGet publication were performed.

Checks performed:

- Independent Dhara Debug/Staging builds passed with XML documentation generation enabled and zero warnings/errors. The complete x64 solution build, including the default packaged app/test build path, passed with zero warnings/errors. FoodHub's unpackaged Debug, Release and Staging builds and the portable database-tool build also passed.
- Unpackaged x64 test run: **92 passed, zero failed, four skipped (96 total)**. The actual packaged LocalFolder test and three SQL integration tests were skipped because their prerequisites were not present. No SQL integration/reset command was executed for this extraction.
- Native lifecycle tests now use the real Dhara assembly, the existing test Application, and plain windows without a fake FoodHub.App or copied library implementations. They cover ordered/duplicate startup, real BackgroundService cancellation, worker-originated stop, programmatic Window.Close, native WM_CLOSE, secondary-window cleanup, cancelled/failed startup, close during startup, service-stop exceptions/timeouts, host disposal and final registry removal.
- Dispatcher tests cover worker-to-UI asynchronous callbacks, affinity after await, callback errors, cancellation before execution, cancellation while queued, and rejected work after a dedicated test queue shuts down. Generic dependency inspection confirms Dhara references no FoodHub assembly.
- Contract tests compare WinUI and portable tooling profile selection, JSON precedence and malformed/duplicate/root-shape failures. Application environment variables remain ignored. Existing persistence, immutable database snapshot, session reset, account rules and Windows-protected session tests remain in the suite.
- Native helper tests verify window owner HWND, input disable/re-enable, monitor-bounded sizing and WinRT picker owner initialization without displaying a picker. Appearance tests verify successful persistence updates both registered windows and preserves unrelated database JSON.
- EF design-time dbcontext info resolved the SQL Server context, localhost and FoodHub_Dev without opening SQL after Core's package references were reduced. App output inspection confirmed Development JSON in Debug and no Development JSON in Release.
- Manual unpackaged Debug run outside the filesystem sandbox: Guest startup and Settings worked, Development tools showed the normal LocalAppData/FoodHub root, Light applied immediately, and local JSON contained Appearance:Theme=Light. Restored the original System preference and closed the main window; the process exited with code 0.

Remaining manual checks: fresh packaged deployment/actual package LocalFolder behavior, the complete authentication-window/customer journey and shutdown while that account window is open, and unusual multi-monitor/DPI arrangements. Native generic ownership/secondary-window shutdown tests do not claim those complete application journeys. Existing package identity and storage paths are preserved; the library does not grant identity or own runtime deployment.

The old NativeWindows and window-host comments were relocated/replaced with documented generic responsibilities in Dhara. The placeholder Class1 and duplicate application implementations were removed. Existing scaffold/copyright comments remain. Library APIs have XML summaries, lifecycle/threading remarks, parameters, returns, exceptions and examples; the library README explains usage, ownership and deferred publication. Local code-only graph output is refreshed and remains ignored.

## Desktop hosting and unified settings — 2026-11-25

This section supersedes earlier environment-variable, theme.txt and legacy-import behavior below.

Implemented Core's DesktopApplicationBuilder/IHostApplicationBuilder adapter, build-metadata environment selection, a general JSON configuration loader and one shared atomic local-settings writer. Base JSON → environment JSON → local JSON is the application precedence. DOTNET_ENVIRONMENT and application-setting environment overrides are ignored. Appearance now uses Appearance:Theme in general settings, applies immediately after a successful save and ignores theme.txt. Database connections remain immutable until restart, with remembered-token reset sequencing retained. Legacy imports and migration-only tests were removed; their historical verification below is no longer current behavior. Existing scaffold/copyright headers remain; path/provider explanations were moved out of database code and expanded in XML documentation.

Checks performed:

- Core, database tool and Debug/Release/Staging x64 WinUI app builds passed with zero warnings/errors. Both unpackaged and default packaged Debug build configurations compiled; this is not a claim of a fresh MSIX deployment.
- EF design-time dbcontext info resolved the maintained SQL Server context, localhost and FoodHub_Dev from Debug defaults without opening SQL.
- Core XML documentation generation passed with no documentation/reference warnings (existing unrelated missing-member documentation warnings were suppressed with NoWarn=1591 for this check).
- Unpackaged x64 tests: **74 passed, zero failed, four skipped (78 total)**, including duplicate-key and invalid-root repair cases. Skips: actual packaged LocalFolder selection and three SQL integration tests requiring FOODHUB_TEST_CONNECTION_STRING. No SQL schema/data reset was performed for this refactor.
- Native-window tests verify launch appearance ordering, cancellation, close/host lifetime and immediate appearance application to main/owned windows after persistence. JSON tests cover independent consumer build metadata, missing metadata, three-layer precedence, ignored environment variables, DI validation/disposal, concurrent feature saves, unrelated-key preservation, malformed-file repair, failed writes and session-reset retry.
- Published the database tool through Debug → Release → Staging into the same artifacts/hosting-publish directory. Debug included base/Development JSON; Release and Staging included only base JSON. A reused Core output directory also removed Development JSON when switching Debug → Release. App output inspection matched these rules. No Staging JSON exists in the repository, so it correctly uses base defaults.
- Manual unpackaged Debug UI: observed Guest startup, Settings populated from Development JSON, Development tools and the normal LocalAppData/FoodHub path. Selecting Light changed the window immediately; local JSON contained Appearance:Theme=Light. Restored the original System preference and closed normally with exit code 0.
- The initial sandboxed manual run could not write its redirected app-data root; it showed safe save-failure feedback and closed with exit code 0. Repeating outside the filesystem sandbox verified normal persistence. Isolated native tests also verify failed persistence leaves the active theme unchanged.

Remaining manual checks: fresh packaged deployment/LocalFolder behavior, database Save/Reset with a remembered authenticated session, and complete account/customer journeys. Existing automated snapshot/reset-marker tests cover the refactored logic; SQL integration and these complete journeys were not rerun here. The local code-only graph was refreshed; generated output remains ignored.


## Current host, storage, and development tooling verification

Implemented constructor-built host composition with generated WinUI startup, MainWindowHostedService, package-aware ILocalStorageService, Core-owned JSON content, and Development-only local-folder access. The prior Baseline/Accounts migration chain, BaselineVerifier, backup/reference/adoption commands, and preservation-only tests were removed. The current schema starts with 20261124142837_InitialCreate and retains the maintained snapshot, SQL procedures, TVP, constraints, and required lookup rows.

- Final unpackaged x64 test build: zero warnings/errors. **65 tests passed, zero failed, one skipped (66 total)** with local SQL enabled. The skipped case specifically requires actual package identity; packaged LocalFolder selection was verified in the real app below. Coverage includes native hosted-window creation/appearance ordering, duplicate startup/stop, cancelled startup, worker-thread Stop marshalling, atomic file persistence, missing-file deletion, traversal rejection, cancelled writes, settings import conflicts/retry/no resurrection, fresh packaged authentication, developer-command environment gating/duplicate/failure handling, reset-target rejection, one-migration schema creation/recreation, accounts and order contracts.
- Ordinary Debug app/administration-tool builds passed with zero warnings/errors. No custom Main or DISABLE_XAML_GENERATED_MAIN was introduced. Existing Windows App SDK deployment defaults were retained.
- Authorized localhost/FoodHub_Dev reset completed without backups. SQL verification showed exactly one InitialCreate migration, zero users/customers/orders, five statuses, and one store-settings row. New registration is required after this intentional reset; no optional demonstration data was loaded.
- Unpackaged Development UI: Settings displayed C:/Users/dashe/AppData/Local/FoodHub; Open local storage folder opened precisely that location in Explorer. Closing the app completed host shutdown with exit code 0.
- Packaged Development UI: Settings displayed the package LocalState folder; Explorer opened that exact root. A settings-migrated.v1 marker and copied theme.txt were present, with no legacy token imported. The app started and closed successfully under its registered debug package identity.
- A Debug executable launched with DOTNET_ENVIRONMENT=Production showed empty database fields and omitted the entire Development/path/button section. This verifies runtime-environment gating independently of build configuration; it exited with code 0. Unit tests also guard direct command execution outside Development.
- Release MSIX generation succeeded. Inspecting the x64 package confirmed only appsettings.json, with an empty production connection and no Development JSON. Debug app, administration-tool, and test outputs all received both Core-owned JSON files without consumer declarations.
- Local code-only Graphify extraction refreshed to 1,032 nodes/2,160 edges; generated graph output remains ignored.
- Release packaging retains two SDK/tooling warnings: missing mspdbcmf.exe prevents symbol packaging; PRI263 concerns a neutral Microsoft.Data.SqlClient resource. No source compilation errors occurred.

The first packaged smoke check reached stale AppX binaries, causing the old deployment-manager activation failure. The ordinary build output correctly evaluated the existing self-contained runtime setting; hashes proved the registered layout's assembly was old. Staging the generated .appxrecipe payload into its existing debug layout made hashes match and the actual packaged UI passed. No deployment policy change or unregister-on-exit runner was used.

Historical scaffold/copyright/generated-file headers were preserved. ConstraintMapping explanations now describe the maintained model rather than the removed historical baseline. Tests use a minimal native window boundary to exercise the real hosted service without customer navigation; session encryption retains its existing binary format. SQL reset and storage setting migration are separate workflows.

Remaining manual acceptance: full GUI credential registration/login and remembered-account restart, settings Save/Reset with actual credentials, and high-text-scale/screen-reader scenarios. Automated service/SQL/storage tests do not claim those full GUI journeys.

Earlier sections record prior checks and are superseded where behavior changed above.

## Builds and automated checks

- Full solution x64 Debug build: passed with zero warnings/errors, using explicit restore and disabled build servers in this environment.
- Unpackaged x64 build with `WindowsPackageType=None` and `WindowsAppSDKSelfContained=true`: passed with zero warnings/errors and launched successfully.
- Before migration to MSTest, the original runners passed 38 account/model/SQL assertions and seven protected-storage assertions. Their meaningful coverage now lives in `FoodHub.WinUI.Test`; the obsolete console projects and template equality/default-Grid samples were removed.
- The migrated application contains 25 discoverable MSTest cases: 15 account-rule/model/script tests, seven Windows-storage tests, and three end-to-end SQL scenarios (fresh accounts/order rules, legacy upgrade preservation, and schema drift).
- With the local SQL test connection configured: all 25 migrated MSTest cases passed, with zero skipped or failed. The unpackaged self-contained x64 test-app build passed with zero warnings/errors.
- Without a test connection: 22 passed, three SQL tests skipped, zero failures. The unconfigured cases use Assert.Inconclusive, so skips are visible in runner/Test Explorer results.
- SQL cases retain disposable database isolation and cleanup, including the deliberate concurrent-registration race. Protected-storage tests retain isolated directories, exact file cleanup, encryption/restoration/corruption checks, and pending-write/sign-out ordering.

Use the restore/build/run commands in [README](../README.md#verification). Optionally set `FOODHUB_TEST_CONNECTION_STRING` to a dedicated test-server identity with CREATE DATABASE permission. A configured connection failure fails the SQL tests rather than hiding it as a skip.

The packaged startup retains the template's Visual Studio Test Explorer integration and publishes the WinUI dispatcher for UITestMethod; packaged execution was not independently exercised in this migration. For reproducible CLI verification, the same application can be built unpackaged/self-contained and hosts Microsoft.Testing.Platform in-process; it publishes the runner exit code and closes the window on completion. The current migrated cases do not require the XAML UI thread; setting up the dispatcher preserves support for future actual UI-component tests.

## Development database reset

The old backup/adoption verification record is superseded by the approved disposable-development workflow below. Existing archived backup/reference artifacts were left alone; no current code depends on them.

## Manual WinUI observations

Using the self-contained executable, observed the branded Home screen, supplied guest image, expanded and compact navigation, guest Profile page, protected Orders redirect, separate login/registration window, required registration fields, scrollable registration form, native disabled owner while modal, and owner re-enablement after closing the account window. Form layout and navigation selection were refined from these visual checks.

Direct execution of the framework-dependent executable without package deployment failed before application code with Windows App SDK runtime activation error REGDB_E_CLASSNOTREG. The documented self-contained launch passed. Packaged deployment was not independently verified.

## Account-window presentation refinement — 2026-11-24

- Reduced initial height from 680 to 600 effective pixels and retained the existing banner colors, logo sizing and promotional-image margins.
- Replaced the combined show/hide form with separate login/registration pages hosted by a Frame using native horizontal slide transitions. Replaced the secondary account button with a click-handled hyperlink footer and removed the Cancel button.
- The x64 unpackaged self-contained application build passed with zero warnings/errors. Manual execution checked both hyperlink routes, the registration scrollbar and bottom submit/return link, the absence of Cancel, initial focus, and owner re-enablement after title-bar close. Password clearing and delegate detachment were inspected in source; no credential submission or database/schema changes were part of this refinement.

## Navigation profile-name timing — 2026-11-24

The navigation label previously changed visibility in PaneOpened/PaneClosed handlers, so expanding the pane waited for animation completion before showing the name. It now follows changes to NavigationView.IsPaneOpen immediately, initializes visibility during window setup, and unregisters the property callback on close. The x64 self-contained application build passed with zero warnings/errors. Manual collapse/expand checks confirmed the avatar remains visible in compact mode and the Guest label is already visible while expansion is still animating. Session restoration and authenticated-name loading rules were not changed.

## Remaining manual acceptance scenarios

These have implementation and lower-layer coverage where applicable, but were not claimed as a complete GUI run:

- Register a disposable customer through the GUI, resume a protected destination, edit contact details/addresses/photo, sign out, and confirm protected history is unavailable.
- Restart the actual app with remembered sign-in checked/unchecked; the storage restart check above uses a new storage instance rather than a full GUI restart with credentials.
- Exercise valid/invalid/oversized/rotated images through the native picker, cancellation, missing/corrupt stored-photo fallback, and referenced-address deletion feedback.
- Simulate database outage during restoration/profile editing, retry deliberately, and expire/revoke a token while Profile remains open.
- Check System/Light/Dark persistence, high text scaling, small window sizes, keyboard-only navigation, screen-reader labels, duplicate submission and closing a window during pending work.

## Local graph and maintenance

Local code-only Graphify extraction was refreshed without cloud calls or semantic document/image extraction. After test migration, the refreshed graph has 787 nodes/1448 edges. The assembly-level test configuration yields no symbols, as expected; top-level database-tool code and the standalone demo seed also require direct inspection where graph coverage is incomplete. Graph output remains ignored.

The existing user change in `.vscode/settings.json` was left untouched. Historical scaffold provenance and template teaching comments were preserved. The old embedded-connection `#warning` was removed because context configuration now comes from external options/environment; EF Power Tools configuration was archived as the user-selected migration workflow replaced regeneration.

## Generic Host and persistent database configuration — 2026-11-24

Implemented Microsoft.Extensions.Hosting 10.0.0, shared JSON/environment configuration, constructor-injected services/view models, next-launch database Settings, and Windows package-identity helpers. Database setup and authentication persistence are independent. The manual ApplicationServices composition facade was replaced; its API explanations now live on the host and factory. The old cancellation-source retention comment was replaced because continuations now capture a token and the source is disposed safely. Historical scaffold and copyright/template headers remain.

- Final x64 unpackaged test build: zero warnings/errors. All **43** tests passed, zero skipped/failed, with local SQL integration enabled: 32 unit/model/configuration cases, seven protected-storage cases, four SQL integration cases. New checks cover provider priority, explicit/build environment, arbitrary working directory, empty/malformed settings, explicit EF options, atomic next-launch saves, unrelated-JSON preservation, persistent token-reset retry, view-model pending fields, cancellation, bounded unreachable-server feedback, failed writes, safe configuration errors, package-identity helpers, and read-only migration checks. SQL cases create and clean up only generated FoodHub_Test databases.
- Unpackaged Debug app: observed Guest startup, Settings populated from Development JSON without FOODHUB_CONNECTION_STRING, disabled edits and available cancellation during a check, and successful SQL/migration feedback. Observed injected Guest Profile and clean host/window shutdown with exit code 0. UI-service resolution remains on the dispatcher; page/window state owns cancellation and subscriptions.
- Clean isolated untrimmed Release publish: launched from the temporary directory, observed Guest and accessible Settings with empty server/database fields, then clean shutdown with exit code 0. Production output contains only appsettings.json with an empty connection. No actual customer database connection or schema was changed.
- Release MSIX build succeeded; inspecting the x64 package confirmed only appsettings.json, with an empty connection, and no Development configuration. Packaging emits existing tooling/resource warnings: missing mspdbcmf.exe prevents symbol packaging, and PRI263 concerns neutral Microsoft.Data.SqlClient.resources.dll. These are recorded separately from compilation. The rebuilt Debug AppX layout was registered and launched with package identity; its Settings loaded Development values and Test Connection confirmed required account migrations.
- Administrative tool build passed; its restricted-network build reported NU1900 vulnerability-feed warnings. It uses the same configuration loader as the app and EF factory. No migration/adoption/reseed command was run against the development database for this change.

Release publishing initially exposed EF trimming warnings, so PublishTrimmed is now false. An old publish directory still contained trimmed runtime assemblies (CoreLib about 9 MB) after republishing; that stale directory crashed in the generated WinRT module initializer. A clean isolated untrimmed publish (CoreLib about 16 MB) passed startup/shutdown. Clean old publish directories when changing trimming/deployment settings. Asset copying and an install-relative icon path were added after the different-working-directory smoke check exposed missing published images. The final standard Release publish was regenerated into a clean output directory and confirmed startup with images and exit code 0.

Remaining manual acceptance: full GUI credential submission and remembered-account restart, Settings Save/Reset/restart with a disposable account, and accessibility/high-scale checks. Session encryption/restore/sign-out and durable database-change reset behavior have automated coverage; those checks are not a claim of a complete GUI login journey. The packaged-run tooling ignored the temporary-name override and unregistered the existing debug identity on exit. The local development registration was restored from the rebuilt AppX layout, then packaged Settings/SQL connectivity was verified directly without that runner. The restored registration remains available. No customer database data was changed.

Local code-only Graphify extraction was refreshed to 927 nodes/1846 edges without cloud/semantic extraction. Generated graph and build/test/publish artifacts remain ignored by Git.

## Default Windows App SDK deployment fix — 2026-11-24

A normal Visual Studio build could still fail in the Windows App SDK module initializer with REGDB_E_CLASSNOTREG while constructing DeploymentInitializeOptions, before App/Generic Host/database code. Earlier successful launch checks explicitly supplied WindowsAppSDKSelfContained=true; that command-line setting had not become the project default.

Both FoodHub and FoodHub.WinUI.Test now default WindowsAppSDKSelfContained to true, while retaining an explicit false override for intentionally framework-dependent deployment. The SDK includes its matching native runtime and selects registration-free activation; the project does not manually suppress a required initializer. This is independent of .NET SelfContained.

- Ordinary x64 application build, with no WindowsAppSDKSelfContained override: passed, zero warnings/errors.
- Evaluated project properties: WindowsAppSDKSelfContained=true, WindowsAppSdkUndockedRegFreeWinRTInitialize=true, and WindowsAppSdkDeploymentManagerInitialize unset.
- Launched that ordinary-build executable from the temporary directory: observed Home and clean exit code 0, with no activation exception.
- Unpackaged test-app build using only Platform=x64 and WindowsPackageType=None: passed, zero warnings/errors. All 43 tests passed with local SQL enabled and no WindowsAppSDKSelfContained command-line override; zero failures/skips.

README now explains the default, the distinction from the .NET runtime, and clean/rebuild/redeploy steps for older output. No runtime installation, package registration change, database change, or exception-swallowing workaround was used for this fix. Local Graphify output was refreshed and remains ignored.


## Basket, category and page polish — 2026-11-30

Implemented the outlined SVG basket, two-column quantity/currency summary, theme-bound acrylic category surfaces with symmetric text spacing, and left-anchored bounded page layouts. Existing staged Dhara changes, the green PNG/XCF work and the basket icon placement were preserved. Concurrent MenuPage XAML formatting was retained. Comments describing the old opaque chips and two-line summary were updated to match the new behavior.

- x64 solution build (`dotnet build FoodHub.slnx -p:Platform=x64 --no-restore --disable-build-servers`): passed with zero warnings/errors. The unpackaged application build also passed with zero warnings/errors after correcting the Toolkit style resource lookup found during runtime verification.
- Actual updated unpackaged executable: Menu loaded all four categories and fictional meals. Inspected the outlined icon at normal size and after summary growth, with no visible SVG clipping. A first launch through the app helper opened the registered older package; verification was repeated against the explicit rebuilt unpackaged executable.
- Confirmed empty summary (0 / LKR 0.00), a single unit (1 / LKR 1,500.00, including 250.00 delivery), and 32,767 units (LKR 40,959,000.00). The long quantity and amount expanded the artwork without truncation. Numeric text was committed with Enter before Confirm; the native stepper also worked.
- Inspected category spacing and surfaces in Light and System appearance (Windows currently dark). Used pointer selection and Right/Space keyboard navigation to select categories; native focus and selected text remained visible. The original Use system setting preference was restored. Theme changes were made through Settings, so this is not evidence of a system theme switch while the same MenuPage instance remained open.
- Basket remained left aligned with navigation expanded and collapsed in a maximized window, and at a narrower approximately 643-pixel window. Settings also remained left aligned. At the narrow width, the large summary moved beneath the Menu title, remained untrimmed, and toolbar overflow remained available.
- The verification app was closed, discarding only the temporary guest basket created for these checks. No order placement, account changes, database reset, migration or seeding was performed.
- Updated XAML/SVG passed XML parsing checks. Local Graphify was refreshed with code-only extraction and no clustering/cloud calls; generated output remains ignored.

Remaining manual checks for this slice: increased Windows text scaling, high contrast, transparency disabled, a system theme change while Menu stays open, category wrapping with long category names, and the authenticated Checkout/Confirmation/Orders/Order Details layouts. Those ordering layouts share the verified capped-star-column structure but were not claimed as a complete authenticated GUI run. No new tests were added for this presentation-only change.


## Three-slice basket expansion — 2026-11-30

Replaced width-driven uniform scaling with three XAML image slices. Long numbers extend only the center gradient; the normal circle, icon and rounded end retain their size. Caption height can still enlarge the artwork for increased Windows text size. The original PNG/XCF, summary API, accessible button behavior, high-contrast fallback and earlier filter/page changes remain. The previous proportional-sizing comment was updated to explain the new height/width behavior.

- x64 solution build and x64 unpackaged application build: both passed with zero warnings/errors using `--no-restore --disable-build-servers`.
- Ran `./scripts/Export-BasketButtonSlices.ps1` twice: all three output SHA256 hashes matched. The script validates source dimensions and gradient boundaries before writing. Separately compared all 280,299 pixels of the source stretch region (columns 401–1099): every pixel matched the one-column gradient strip. The original PNG/XCF have no Git changes.
- Actual rebuilt unpackaged app, current System/Dark appearance: inspected empty, single-item (LKR 1,500.00) and 32,767-item (LKR 40,959,000.00) summaries. The long summary widened while its height, circle and icon remained visually unchanged. No visible slice seams or clipped labels at the current display scaling.
- Checked normal, maximized and approximately 643-pixel window widths. At the narrow width the summary moved below the title, retained its full amount and kept the same circle size. Live basket updates remained functional.
- Closed the verification app, discarding the temporary guest basket. No orders, account changes, database setup or Windows appearance/scaling settings were changed. No new dependencies or custom graphics APIs were introduced.
- XAML XML parsing and `git diff --check` passed. Local code-only Graphify extraction was refreshed without clustering/cloud calls; generated output remains ignored.

Remaining manual verification for this follow-up: other monitor DPI/display scaling, increased Windows text size, Light appearance, high contrast, and keyboard activation. These were preserved in code but were not claimed as new runtime checks during this slice. No new automated tests were added for this presentation-only change.


### Slice-join seam correction — 2026-11-30

The supplied screenshot exposed a one-pixel dark green line at the circle-to-strip join despite matching source colors. The center strip now renders first and overlaps one effective pixel underneath each cap, covering fractional-pixel sampling gaps without changing the cap bounds, button size or source assets. The drawing-order comment explains this correction.

- x64 solution build with `WindowsPackageType=None`, `--no-restore` and `--disable-build-servers`: passed with zero warnings/errors.
- Launched the rebuilt unpackaged app, opened Menu, and inspected the empty basket button plus a close-up of its captured image: no visible vertical line at either join at the current display scaling. Closed the verification app afterward.
- `git diff --check` passed. Existing staged changes were retained; only the seam correction and related documentation were added on top. Local code-only Graphify output was refreshed and remains ignored. Other monitor DPI, hover/pressed states and accessibility settings were not re-exercised for this small correction.
