BUSGO - PAYMENT + SEAT SELECTION FIX

Fixed in this version:
1. Seat selection click reliability fixed.
2. Global seat CSS pointer-events issue removed.
3. Maximum 10 active-ticket selection remains enforced.
4. Failed/cancelled SSLCommerz sessions now release the pending booking/seat.
5. Existing stale Pending bookings with Failed/Cancelled payments are automatically released when My Bookings loads.
6. SSLCommerz Sandbox V4 endpoint and required customer fields configured.
7. SSLCommerz browser callback URLs use a public ngrok base URL instead of localhost.
8. Success/Fail/Cancel callbacks accept both GET and POST.
9. IPN duplicate processing is handled safely.
10. Payment page wording updated to SSLCommerz Sandbox.
11. Store ID corrected to the current BusGo sandbox Store ID.

BEFORE RUNNING
- Put your current SSLCommerz Store Password in appsettings.json under SSLCommerz:StorePassword.
- Keep the ngrok tunnel running at the PublicBaseUrl configured in appsettings.json.
- If ngrok gives a new domain, update SSLCommerz:PublicBaseUrl and the IPN URL in the SSLCommerz dashboard.
- Run the project and test: Search -> Select Seat -> select A1/A2 -> Continue -> Payment.

DATABASE
- No new EF migration is required for these fixes.
- The existing AddPaymentTransactionId migration is already part of the project.

SECURITY
- Do not commit or share the Store Password. If a real Store Password has previously been exposed, regenerate it in the SSLCommerz dashboard and update the local appsettings.json.
