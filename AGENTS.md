# UI conventions

- Keep all interface screens in one consistent visual style and follow the existing buttons, tables, forms, spacing, and interaction patterns.
- Use icon buttons for interface actions. Every icon button must have a tooltip (`title`) and an accessible label (`aria-label`). Keep text buttons for form actions such as “Save” and “Cancel”, where that is already the established pattern.
- Give all action icon buttons the same light background and neutral border. Variants may change only the icon color and hover tint; the frame color must stay the same across normal, primary, and danger icon buttons.
- Style “Add” and “Create” icon buttons with an accent-colored icon on that shared light bordered button. Do not use a solid accent-colored fill for icon buttons.
- In editable table lists, double-clicking a row is the default shortcut for opening its edit popup whenever the row has an explicit edit action. Keep the edit icon button, and do not trigger row editing from double-clicks inside the actions area or another interactive control. Mark such rows with a pointer cursor and a subtle hover highlight so the interaction is discoverable.
- Use the shared dropdown components and global dropdown styles everywhere. Searchable dropdowns may add text search, but their field height, border, arrow, option panel, spacing, and selection check must match every other dropdown.
- Move items between hierarchical directory groups through a parent-group selector in the edit popup. Show full group paths, allow the root level, and exclude the moved group together with all its descendants.

# Architecture conventions

- Use the Backend-for-Frontend (BFF) approach for the main API and every microservice. The web interface calls the main API only; it must not call internal microservices directly.
- Load each page or form workspace with one API request that returns a ready-to-render aggregate. Do not orchestrate service calls or assemble reference data across services in JavaScript.
- For document lists, list endpoints and workspaces must return only the fields required to display the list. Do not include full document contents, line items, or complete reference directories; resolve names and other display substitutions on the server into ready-to-render fields.
- A document edit form must load its complete editing data through a dedicated API endpoint and form DTO independent from the list contract. Do not reuse a list item as the full source for the edit form.
- The main BFF API performs the required internal calls to microservices, combines their responses with local data, and exposes the resulting page model.
- Keep save, update and delete actions as explicit commands. Workspace aggregation rules apply to data loading and screen/form models.
- Open every create and edit form in a modal popup; do not place editing forms inline on the page. Keep multi-row data-entry forms compact, make rows easy to scan and edit, and show validation or save errors inside the popup.
- Keep editing popups resizable within the viewport. Preserve a usable minimum size and internal scrolling so resizing never hides form controls.
- Persist a user-resized popup’s width and height independently for each popup type through the authenticated `/api/user-settings` storage in the database, and restore that size the next time the same popup opens. Do not use browser storage for application preferences.
- Keep the left navigation compact. Group related sections into collapsible groups instead of adding every section as a top-level item. Use a short, clear group title and a subtle background for the expanded group. Align child items with the main menu, give them icons, animate expansion smoothly, and highlight the active child as an inset accent pill.
