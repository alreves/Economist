# UI conventions

- Keep page-level explanatory text off the main canvas. Put a plain info icon next to the page title and show the description as a tooltip on hover or keyboard focus.
- Keep all interface screens in one consistent visual style and follow the existing buttons, tables, forms, spacing, and interaction patterns.
- Use icon buttons for interface actions. Every icon button must have a tooltip (`title`) and an accessible label (`aria-label`). Keep text buttons for form actions such as “Save” and “Cancel”, where that is already the established pattern.
- Give all action icon buttons the same light background and neutral border. Variants may change only the icon color and hover tint; the frame color must stay the same across normal, primary, and danger icon buttons.
- Style “Add” and “Create” icon buttons with an accent-colored icon on that shared light bordered button. Do not use a solid accent-colored fill for icon buttons.
- In editable table lists, double-clicking a row is the default shortcut for opening its edit popup whenever the row has an explicit edit action. Keep the edit icon button, and do not trigger row editing from double-clicks inside the actions area or another interactive control. Mark such rows with a pointer cursor and a subtle hover highlight so the interaction is discoverable.
- Use the shared dropdown components and global dropdown styles everywhere. Searchable dropdowns may add text search, but their field height, border, arrow, option panel, spacing, and selection check must match every other dropdown.
- Move items between hierarchical directory groups through a parent-group selector in the edit popup. Show full group paths, allow the root level, and exclude the moved group together with all its descendants.

# Architecture conventions

- Use the Backend-for-Frontend (BFF) contract in the microservice that owns the entity displayed by a screen or form. The web interface calls that owning service through its public proxy prefix; do not introduce a central facade API for entities owned elsewhere.
- A browser may call only the public API of the owning service. Internal service-to-service API calls are made by backend code, never orchestrated by the browser or JavaScript.
- Load each page or form workspace with one API request to the owning service and return a ready-to-render DTO. If the screen needs data owned by another service, the owning service calls that service through its internal API with the current user context, combines the data on the backend, and returns one complete DTO.
- For document lists, list endpoints and workspaces must return only the fields required to display the list. Do not include full document contents, line items, or complete reference directories; resolve names and other display substitutions on the server into ready-to-render fields.
- A document edit form must load its complete editing data through a dedicated API endpoint and form DTO independent from the list contract. Do not reuse a list item as the full source for the edit form.
- Entity ownership decides API ownership: articles are read from `Articles.Api`, organizations from `Organization.Api`, settings from `UserSettings.Api`, and each document from the microservice that stores it. A service must not proxy another service's entity API for the web client.
- Each owning service resolves its own display substitutions and form options. For example, document services fetch subdivisions or articles through internal APIs instead of receiving complete reference directories from the web client.
- Keep save, update and delete actions as explicit commands. Workspace aggregation rules apply to data loading and screen/form models.
- Open every create and edit form in a modal popup; do not place editing forms inline on the page. Keep multi-row data-entry forms compact, make rows easy to scan and edit, and show validation or save errors inside the popup.
- Keep editing popups resizable within the viewport. Preserve a usable minimum size and internal scrolling so resizing never hides form controls.
- Persist a user-resized popup’s width and height independently for each popup type through the authenticated User Settings microservice and its database storage, and restore that size the next time the same popup opens. Do not use browser storage for application preferences.
- Keep the left navigation compact. Group related sections into collapsible groups instead of adding every section as a top-level item. Use a short, clear group title and a subtle background for the expanded group. Align child items with the main menu, give them icons, animate expansion smoothly, and highlight the active child as an inset accent pill.
