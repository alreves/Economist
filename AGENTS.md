# UI conventions

- Keep all interface screens in one consistent visual style and follow the existing buttons, tables, forms, spacing, and interaction patterns.
- Use icon buttons for interface actions. Every icon button must have a tooltip (`title`) and an accessible label (`aria-label`). Keep text buttons for form actions such as “Save” and “Cancel”, where that is already the established pattern.
- Keep multi-row data-entry forms compact. Prefer collapsible sections or modal forms, avoid unnecessary vertical expansion, and make the rows easy to scan and edit without growing the underlying page excessively.
- Keep the left navigation compact. Group related sections into collapsible groups instead of adding every section as a top-level item. Use a short, clear group title and a subtle background for the expanded group. Align child items with the main menu, give them icons, animate expansion smoothly, and highlight the active child as an inset accent pill.
