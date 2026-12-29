# HOMEmind — maintenance and shop upgrade
Base: HOMEmind-11-AI-Reports-UI-Unified-Mindo.zip.

## Start
Back up the existing SQL Server database before starting. No existing database is reset and no account/Identity/role configuration is changed. Startup applies the new explicit additive migration `20261228210000_ShopReviewsAndInvoiceSignatures` using the existing migration mechanism. The repository already uses hand-authored migrations with an older snapshot; the snapshot was not regenerated because this workspace has no .NET SDK. Do not generate another migration for these same columns/tables.

## Test in the user's Windows .NET 10 environment
1. Run `dotnet build` (and the project's normal restore if necessary).
2. Run `dotnet run --project tests/HOMEmind.RegressionTests`. Optional isolated SQL integration tests: set HOMEMIND_TEST_SQL to your test SQL instance; tests create and delete their own randomly named test database.
3. Sign in with an individual customer; request an out-of-warranty technician. In the technician workspace accept the request, write estimate, send it. Check the customer view and reject once, then revise and approve. Only now Start repair should be available.
4. Start repair; customer and technician status displays should refresh in about 10 seconds. Finish repair, record fault, work, parts/labor and testing; invoice cannot exceed approved estimate.
5. Customer signs by typing their name (authenticated confirmation; not a digital certificate or drawn signature) and reports cash. Technician opens Earnings and enters their signature when receiving cash. Both signatures + timestamps should show on the final invoice and receipt, and the request should be Completed. Repeat with configured PayPal sandbox; paid status must remain separate from final completion until technician signs. Old unsigned settled records retain their existing status; warranty and company flows retain existing financial behavior.
6. In Shop check sidebar category, brand, agent, search, price, sort, reset; verify filtering and paging, and same-category compare. Compare 2–4 compatible products. On narrow screens expand Filters.
7. View and order a product. No review form before paid + delivered. Complete delivery as agent; customer can rate from Orders or Details (including a sold-out product) and update their one review. Confirm agent receives an alert and can see only reviews on their own products. Attempt POST review from an unrelated buyer (must be forbidden).
8. Check English/Arabic, RTL, Dark Mode and mobile widths. Check the existing AI assistant and public pages remain unchanged.

## Verification in this workspace
Static inspection and JavaScript syntax checks only, no actual .NET SDK, SQL Server, browser login, or PayPal sandbox test available here. The new migration has not been executed. The original project ZIP is unchanged.
