# Google Stitch prompts: Online Hotel Booking System (blue and white)

How to use these:
- Create one Stitch project, choose **Web** (desktop), and paste one prompt per screen.
- Generate the **Style base** screen first (prompt 0). For every other prompt, Stitch keeps the style better if you generate it in the same project. If it drifts, paste the style block again at the top of the prompt.
- Ask for small fixes afterwards in plain words, for example "make the sidebar narrower" or "use the same navy header as the previous screen".
- The app name used below is **StayEase**. Change it everywhere if your group picked another name.

---

## Style block (copy to the top of any prompt if colours drift)

> Visual style: clean, modern, professional hotel booking web app. Colour palette strictly blue and white: primary blue #1E5EFF, dark navy #0B2A5B for headers and sidebar, light blue #EAF1FF for section backgrounds and hover states, white #FFFFFF for cards and page background, soft grey #6B7280 for secondary text, borders #E5E7EB. Accents only for status: green for success/confirmed, amber for pending, red for cancelled/errors. Font: Inter or Poppins. Rounded corners (12px on cards, 8px on buttons and inputs), soft shadows, generous white space, simple line icons. Desktop width 1440px, responsive layout.

---

## 0. Style base / design system

> Design a style guide page for a hotel booking web app called StayEase. Show: the logo (a simple blue house or key icon with the word StayEase in navy), the colour palette as swatches (primary blue #1E5EFF, navy #0B2A5B, light blue #EAF1FF, white, grey #6B7280, plus green, amber and red for status), typography scale in Inter (H1 to body and caption), primary/secondary/outline/danger buttons, text inputs with label, error state and helper text, a date picker, dropdown, checkbox, toggle, status badges (Pending, Confirmed, Checked-in, Checked-out, Cancelled; and room status Available, Occupied, Cleaning, Out of service), a data table row, a card, a pagination bar and a toast notification. Blue and white only, clean and modern.

---

## Public screens (Visitor)

### 1. Home page with search

> Design the home page of StayEase, an online hotel booking website for a hotel group with hotels in several cities. Top navigation bar in white with the blue logo on the left, links Home, Hotels, Destinations, About, and on the right "Log in" (outline button) and "Sign up" (solid blue button). Full-width hero with a soft blue gradient and a hotel photo, headline "Book your perfect stay in one click", subtitle, and a large white search card with fields: Destination (city), Check-in date, Check-out date, Adults, Children, Rooms, and a big blue "Search" button. Below: "Popular destinations" row of city cards with photos, "Featured hotels" grid of hotel cards (photo, name, city, star rating, guest rating, "from 45,000 FCFA / night", "View" button), a "Why book with us" strip with 4 icons (best price, free cancellation up to 48h, secure payment, 24/7 support), and a navy footer with links and contacts. Blue and white palette (#1E5EFF, #0B2A5B, #EAF1FF, white), Inter font, rounded cards, soft shadows.

### 2. Search results with filters and sorting

> Design a hotel search results page for StayEase. At the top, a compact search bar showing the current search (Destination: Douala, dates, 2 adults, 1 child, 1 room) with a "Modify search" button. Left column: filter panel in a white card with Price range slider, Stars (1 to 5 checkboxes), Amenities checkboxes (Wi-Fi, Pool, Parking, Breakfast, Air conditioning, Gym), Room type (Single, Double, Suite, Family), Customer rating (9+, 8+, 7+), and "Apply filters" / "Reset" buttons. Right column: results count "24 hotels available", a "Sort by" dropdown (Price low to high, Price high to low, Stars, Rating, Popularity), and a list of horizontal hotel cards: photo, name, star icons, city and address, amenity icons, rating badge "8.7 Excellent · 132 reviews", price per night and total for the stay, a green "Available" tag, and a blue "See rooms" button. Pagination at the bottom. Blue and white style, clean and airy.

### 3. Hotel details

> Design a hotel details page for StayEase. Photo gallery at the top (one large image and four small ones, "See all photos" button). Below: hotel name, stars, city and address with a small map preview, rating badge and number of reviews. Tabs: Overview, Rooms, Amenities, Reviews, Policies. Overview shows the description. Amenities shows an icon grid (Wi-Fi, Pool, Parking, Restaurant, Spa, Laundry). Rooms section lists available room types as cards: photo, room type name (Single, Double, Suite), capacity icons, bed type, equipment, price per night for the selected dates, "Select room" blue button; one room shows a greyed "Not available for your dates" state. Reviews section shows the average score with bars and 3 review cards. Policies shows "Free cancellation until 48 hours before arrival; fees apply after". A sticky right card shows the selected dates and guests with a "Book now" button. Blue and white palette.

### 4. Room details (modal or page)

> Design a room details modal for StayEase on top of a dimmed hotel page. White modal with rounded corners: image carousel, room type "Deluxe Double Room", capacity "2 adults, 1 child", bed type "1 Queen bed", size, equipment list with icons (TV, air conditioning, minibar, safe, desk, bathtub), price per night with a note "Price depends on season", a small seasonal price table (Low season, High season, Weekend), and a blue "Select this room" button plus a "Close" link. Blue and white style.

### 5. Sign up (customer registration)

> Design a registration page for StayEase. Split layout: left half a blue (#1E5EFF to #0B2A5B gradient) panel with a hotel photo, the logo and the text "Create your account and manage your bookings easily". Right half a white form: First name, Last name, Email, Phone number, Password, Confirm password, with a password-strength bar and the rules "At least 8 characters, one uppercase, one number, one symbol", a checkbox "I accept the terms", a full-width blue "Create account" button and "Already have an account? Log in". Show one field in error state with a red message "Passwords do not match". Clean blue and white.

### 6. Log in

> Design a login page for StayEase with the same split layout as the sign-up page: left blue gradient panel with the logo and the text "Welcome back", right white card with Email, Password (show/hide icon), "Remember me" checkbox, "Forgot password?" link, full-width blue "Log in" button, and "New here? Create an account". Add a small error banner style above the form: "Invalid email or password". One login page for all roles (customer, receptionist, hotel manager, administrator). Blue and white.

---

## Customer (registered user) screens

### 7. Customer dashboard

> Design the customer dashboard of StayEase. Top navbar in white with logo, search shortcut, and the user avatar menu (Profile, My bookings, Payments, Log out). Greeting "Hello, Elomba 👋". Summary cards in a row: Upcoming stays, Completed stays, Total spent, Reviews written. A large "Next stay" card with hotel photo, hotel name, dates, room type, reference "BK-2026-00123", status badge "Confirmed" (green), and buttons "View booking", "Modify", "Cancel". Below, a "Recent bookings" table and a "Leave a review" card for a completed stay. Light blue page background (#EAF1FF) with white cards, primary blue #1E5EFF buttons, navy text.

### 8. Booking summary (before confirmation)

> Design a booking summary page for StayEase with a 3-step progress bar at the top: 1 Summary (active), 2 Payment, 3 Confirmation. Left column: guest details form (name, email, phone, special requests) and optional extras as checkboxes with prices (Breakfast per night, Airport transfer, Late check-out). Right column: a sticky white summary card with hotel photo and name, room type, check-in and check-out dates, number of nights, guests, a price breakdown "3 nights × 45,000 FCFA", "Breakfast", "Taxes (19.25%)", a bold "Total", a note "Free cancellation until 48 hours before arrival", and a blue "Continue to payment" button. Show a validation message example: "Number of guests exceeds room capacity (max 3)". Blue and white.

### 9. Simulated payment

> Design a simulated payment page for StayEase, step 2 of 3 in the progress bar. A notice banner in light blue: "Demo payment: no real money is charged". Choice between "Pay deposit (30%)" and "Pay in full" as two selectable cards with amounts. Card form: Cardholder name, Card number with card brand icon, Expiry date, CVV, with validation states (one field showing "Invalid card number" in red). A lock icon with "Your card details are not stored". Order summary card on the right with total and amount to pay now, and a full-width blue "Pay 135,000 FCFA" button. Blue and white, trustworthy, clean.

### 10. Booking confirmation (printable)

> Design a booking confirmation page for StayEase, step 3 of 3. A large green check icon with "Your booking is confirmed!" and the unique reference "BK-2026-00123" in a highlighted light blue box. A printable confirmation card: hotel name and address, guest name, room type, check-in and check-out dates with times, number of nights and guests, amount paid, remaining balance, status badge "Confirmed", cancellation policy, and a QR code. Buttons: "Print confirmation", "Download invoice", "Go to my bookings". Blue and white, layout that looks good when printed.

### 11. My bookings (booking history)

> Design a "My bookings" page for StayEase. Tabs: Upcoming, Completed, Cancelled, All. A search field by reference or hotel and a date filter. A list of booking cards or a table with columns: Reference, Hotel, Room, Dates, Total, Status badge (Pending amber, Confirmed green, Checked-in blue, Checked-out grey, Cancelled red), Actions (View, Modify, Cancel, Print, Review). Pagination at the bottom. Also show a cancel confirmation dialog: "Cancel booking BK-2026-00123? Free cancellation ends 48 hours before arrival. A cancellation fee of 20% applies." with "Keep booking" and red "Cancel booking" buttons. Blue and white.

### 12. Modify reservation

> Design a "Modify reservation" page for StayEase. Shows the current booking on the left (hotel, room, dates, guests, total) and an edit form on the right: new check-in and check-out dates, number of adults and children, room type selector, with live availability message "Room available for the new dates" in green or "Not available, choose other dates" in red. A price difference card ("New total", "Already paid", "Difference to pay") and buttons "Save changes" (blue) and "Back". Show the rule hint "Check-out must be after check-in". Blue and white.

### 13. Payments and invoices

> Design a "Payments & invoices" page for StayEase. Summary cards: Total paid, Outstanding balance, Number of invoices. A table of payments: Date, Booking reference, Hotel, Type (Deposit, Full payment, Extra services), Amount, Card (•••• 4242), Status, and a "View invoice" link. Next to it or as a modal, an invoice preview: StayEase logo, invoice number, billing details, line items (room nights, breakfast, restaurant, laundry, taxes), total, paid, balance, and "Print" / "Download PDF" buttons. Blue and white.

### 14. Write a review

> Design a "Rate your stay" page for StayEase, available only after check-out. Hotel photo and stay summary at the top (hotel, dates, room). A 1 to 5 star overall rating, optional sub-ratings (Cleanliness, Comfort, Staff, Location, Value) as small star rows, a comment text area with character counter, and a blue "Submit review" button. Show an info note "Only guests with a completed stay can leave a review". Blue and white, friendly.

### 15. Profile

> Design a customer profile page for StayEase. Left: avatar with "Change photo". Right: tabs Personal information (first name, last name, email, phone, address, nationality) and Security (current password, new password, confirm, password rules). "Save changes" blue button and a success toast "Profile updated". Blue and white.

---

## Receptionist screens (front desk)

### 16. Receptionist dashboard: today's arrivals and departures

> Design the receptionist dashboard for StayEase, a hotel front desk web app. Navy (#0B2A5B) left sidebar with white icons and labels: Dashboard, Arrivals & Departures, Walk-in booking, Room status, Extra services, Log out; the hotel name "StayEase Douala" at the top. Main area on a light blue background: date "Today, 20 Dec 2026", stat cards (Arrivals today 12, Departures today 9, Occupied rooms 46/60, Rooms to clean 7). Two tables side by side: "Today's arrivals" (Guest, Reference, Room type, Room no., Nights, Status, blue "Check in" button) and "Today's departures" (Guest, Room no., Balance due, "Check out" button). Search by guest or reference at the top. White cards, blue buttons.

### 17. Check-in / check-out

> Design a check-in screen for StayEase reception. Booking details card (guest name, ID number field, phone, reference, dates, room type, guests, amount paid, balance). A room assignment dropdown showing only available rooms of that type (e.g. Room 204, 207, 210). Checkbox "ID verified". Big blue "Confirm check-in" button. Next to it, a check-out panel for another guest showing the final bill: room nights, extra services added during the stay (restaurant, laundry, spa) with dates and amounts, taxes, total, already paid, balance due, payment method select, and "Confirm check-out & print invoice" button. Show a warning badge "Guest must be checked in before check-out" in disabled state for a not-yet-checked-in booking. Blue and white, sidebar in navy.

### 18. Walk-in reservation

> Design a "New walk-in reservation" page for StayEase reception staff. A form in white cards: guest details (name, phone, email, ID), stay details (check-in today by default, check-out date, adults, children), an availability panel that lists available room types and rooms with prices for those dates, selected room highlighted in light blue, extras checkboxes, a price summary card (nights, rate, taxes, total) and payment options (Pay now, Pay at check-out). Buttons "Create reservation & check in" (blue) and "Cancel". Navy sidebar, blue and white.

### 19. Room status board

> Design a room status board for StayEase reception. Filters at the top: Floor, Room type, Status. A grid of room tiles (Room 101, 102, ...) grouped by floor, each tile showing the room number, type, and a coloured status: Available (green), Occupied (blue), Cleaning (amber), Out of service (red/grey), with the guest name on occupied rooms. Clicking a tile opens a small popover to change the status. A legend with counts for each status. Navy sidebar, white tiles, light blue background.

### 20. Record additional services

> Design an "Add extra services" screen for StayEase reception. Select a current guest or room (search field showing "Room 204 – Elomba B."). A list of services from the hotel catalogue with prices (Restaurant, Laundry, Spa, Minibar, Room service) with quantity steppers and a date field, and an "Add to bill" button. Below, a table of services already recorded for this stay with date, service, quantity, amount, and a running total "Added to final bill". Navy sidebar, blue and white.

---

## Hotel manager screens

### 21. Hotel manager dashboard (reports)

> Design a hotel manager analytics dashboard for StayEase. Navy sidebar with: Dashboard, My hotel, Room types, Rooms, Seasonal prices, Extra services, Reservations, Reviews, Reports, Log out. Top bar with hotel selector "StayEase Douala" and a period filter (This week, This month, This year, Custom). KPI cards: Occupancy rate 78%, Revenue this month 12,450,000 FCFA, Bookings 320, Cancellations 18. Charts: a line chart of revenue per month, a bar chart of occupancy rate per week, a donut chart of most booked room types (Double, Suite, Single, Family), and a small table "Latest reservations". An "Export report" button (PDF/Excel). Charts in shades of blue only, on white cards over a light blue background.

### 22. Manage hotel profile and amenities

> Design a "My hotel" management page for StayEase hotel managers. Form in white cards: hotel name, city, address, stars selector, description text area, photo uploader with thumbnails and drag and drop, and an amenities checklist with icons (Wi-Fi, Pool, Parking, Restaurant, Spa, Gym, Air conditioning, Airport shuttle). "Save changes" blue button. Navy sidebar, blue and white.

### 23. Room types (CRUD list + form)

> Design a "Room types" management page for StayEase. Header with title and a blue "+ Add room type" button. A toolbar with search, filter by capacity, and sort. A data table: Name (Single, Double, Suite, Family), Capacity, Bed type, Equipment (chips), Base price, Number of rooms, Actions (edit, delete icons). Pagination at the bottom ("Showing 1–10 of 14"). A right-side drawer form "Edit room type" with fields name, capacity adults/children, bed type, equipment multi-select, description, photos, and Save/Cancel. A delete confirmation dialog in red. Navy sidebar, blue and white.

### 24. Rooms inventory

> Design a "Rooms" inventory page for StayEase. Toolbar: search by room number, filters by floor, room type and status, sort, and "+ Add room". Table: Room no., Floor, Room type, Status badge (Available, Occupied, Cleaning, Out of service), Last cleaned, Actions. Pagination. An "Add room" modal with room number, floor, room type dropdown, status, notes, and validation message "Room number already exists". Navy sidebar, blue and white.

### 25. Seasonal prices

> Design a "Seasonal prices" page for StayEase hotel managers. A table or matrix with room types as rows (Single, Double, Suite, Family) and seasons as columns (Low season, High season, Weekend) showing the price per night in FCFA, each cell editable. Above it, a list of season periods with date ranges (e.g. High season 15 Dec – 10 Jan, 1 Jul – 31 Aug) and "+ Add period" button. A small preview calculator: pick a room type and dates, see the computed total. "Save prices" blue button. Navy sidebar, blue and white.

### 26. Extra services catalogue

> Design an "Extra services" catalogue page for StayEase hotel managers: a grid or table of services (Restaurant, Laundry, Spa, Airport transfer, Breakfast) with icon, name, category, price, unit (per item, per person, per night), active toggle, and edit/delete actions, plus a "+ Add service" button and form modal. Navy sidebar, blue and white.

### 27. Hotel reservations list

> Design a "Reservations" page for the hotel manager in StayEase. Filters: date range, status, room type, search by guest or reference. Table: Reference, Guest, Room type, Room no., Check-in, Check-out, Nights, Total, Paid, Status badge, View action. Sorting arrows on headers, pagination, and an "Export" button. A details side panel for a selected reservation with timeline (Created, Paid deposit, Checked in). Navy sidebar, blue and white.

### 28. Customer reviews

> Design a "Customer reviews" page for StayEase hotel managers. Top: average rating 8.6 with a bar breakdown of 1 to 5 stars and sub-scores (Cleanliness, Staff, Location, Value). Filters by rating and date. A list of review cards: guest name and avatar, stay dates, room type, star rating, comment. Navy sidebar, blue and white.

### 28b. Hotel reports (detailed report and export)

> Design a "Reports" page for the hotel manager in StayEase, separate from the dashboard. Navy (#0B2A5B) sidebar with the "Reports" item highlighted. Top filter bar in a white card: Report type tabs (Occupancy, Revenue, Cancellations, Room types), period picker (date range with presets This month, Last 3 months, This year), room type filter, and a blue "Generate report" button. Summary row of KPI cards: Occupancy rate 78% (+5% vs last period), Revenue 12,450,000 FCFA, Average daily rate 42,000 FCFA, Cancellations 18 (5.6%), Nights sold 1,240. Main area: a large line chart of occupancy rate and revenue per day/month with a toggle, a bar chart "Revenue by room type", a donut chart "Most booked room types", and a small chart "Cancellations per month". Below, a detailed data table: Period, Rooms available, Rooms sold, Occupancy %, Revenue, Cancellations, Average rate, with sorting and pagination. Top right: "Export report" split button (PDF, Excel, CSV) and a "Print" button. Show an export success toast "Report exported". Charts only in shades of blue (#1E5EFF, #0B2A5B, #7FA6FF, #EAF1FF), white cards on a light blue background, Inter font.

---

## Administrator screens

### 29. Administrator dashboard (global reports)

> Design the administrator dashboard for StayEase, the hotel group's platform. Navy sidebar: Dashboard, Hotels, Staff accounts, Reports, Audit logs, Settings, Log out. Filters at top: Period and Hotel (All hotels, Douala, Yaoundé, Kribi). KPI cards: Total hotels 5, Active hotels 4, Total bookings, Group revenue, Average occupancy, Cancellations. Charts: revenue by hotel (bar chart), bookings over time (line), occupancy by city (horizontal bars). A table "Hotels performance" with hotel, city, occupancy, revenue, rating, status. All charts in blue tones, white cards, light blue background.

### 30. Manage hotels

> Design a "Hotels" management page for the StayEase administrator. Toolbar: search, filter by city and status (Active, Suspended), sort, and "+ Create hotel". Table or cards: hotel photo thumbnail, name, city, stars, manager assigned, number of rooms, status toggle Active/Suspended with a note "Suspended hotels are hidden from search", actions edit/delete. Pagination. A "Create hotel" form modal with name, city, address, stars, description, photos. Navy sidebar, blue and white.

### 30a. Create hotel modal (administrator)

> Design the "Create hotel" modal for the StayEase administrator. Background: the Hotels management page (navy #0B2A5B sidebar with "Hotels" highlighted, hotels table, and the blue "+ Create hotel" button at top right that was just clicked), dimmed with a dark overlay. Centered white modal, about 760px wide, rounded corners (12px), soft shadow, with the header "Create hotel", subtitle "Add a new hotel to the group" and a close (X) icon. Inside, a compact two-column form with the content scrolling inside the modal: Hotel name, Star rating (1 to 5 clickable stars), City dropdown (Douala, Yaoundé, Kribi, Limbé, Bafoussam), Address, Phone, Email, Description text area, a small drag-and-drop photo upload zone with 2 thumbnails, amenities as selectable chips with icons (Wi-Fi, Pool, Parking, Restaurant, Spa, Gym, Air conditioning, Laundry) with selected chips filled in blue, "Assign hotel manager" searchable dropdown, and a "Status" toggle Active / Suspended with the helper text "Suspended hotels do not appear in search results". Required fields marked with a blue asterisk; one validation error in red under Hotel name: "Hotel name is required". Modal footer with "Cancel" (outline) and "Create hotel" (solid blue #1E5EFF) buttons. Inter font, rounded inputs (8px), blue and white palette.

### 30b. Reports (administrator)

> Design a "Reports" page for the StayEase administrator, separate from the admin dashboard. Navy (#0B2A5B) sidebar with the "Reports" item highlighted. Top filter bar in a white card: Hotel multi-select (All hotels, StayEase Douala, StayEase Yaoundé, StayEase Kribi), City filter, period picker (date range with presets This month, Last quarter, This year, Custom), Report type tabs (Overview, Revenue, Occupancy, Bookings & cancellations, Customers), and a blue "Generate report" button. KPI cards across the group: Group revenue 58,900,000 FCFA (+8% vs last period), Average occupancy 74%, Total bookings 1,480, Cancellation rate 6.1%, New customers 312, Average rating 8.5. Charts: grouped bar chart "Revenue by hotel per month", line chart "Occupancy rate by hotel" with one blue shade per hotel, horizontal bar chart "Bookings by city", donut chart "Booking channel: online vs walk-in", and a small chart "Cancellations per hotel". A "Compare hotels" table: Hotel, City, Rooms, Occupancy %, Revenue, Average rate, Bookings, Cancellations, Rating, with sorting, a ranking badge for the top hotel, and pagination. Top right: "Export report" split button (PDF, Excel, CSV) and "Print". Show the active filters as removable chips (e.g. "Period: Jan–Dec 2026", "Hotels: All"). Charts only in shades of blue (#1E5EFF, #0B2A5B, #7FA6FF, #BFD3FF, #EAF1FF), white cards on a light blue background, Inter font.

### 31. Staff accounts

> Design a "Staff accounts" page for the StayEase administrator. Table: Name, Email, Role badge (Administrator, Hotel manager, Receptionist), Assigned hotel, Status (Active/Disabled), Last login, Actions. Search, filter by role and hotel, pagination, "+ Create staff account" button. A form drawer: full name, email, phone, temporary password, Role dropdown, Assigned hotel dropdown, and a permissions preview list showing what this role can access. Navy sidebar, blue and white.

### 31a. Create staff account modal (administrator)

> Design the "Create staff account" modal for the StayEase administrator. Background: the Staff accounts page (navy #0B2A5B sidebar with "Staff accounts" highlighted, staff table with role badges, and the blue "+ Create staff account" button at top right that was just clicked), dimmed with a dark overlay. Centered white modal, about 680px wide, rounded corners (12px), soft shadow, with the header "Create staff account" and a close (X) icon. Form: First name and Last name side by side, Email, Phone number; Role selector as three small selectable cards with icons (Administrator, Hotel manager, Receptionist), the selected one outlined in blue #1E5EFF; "Assigned hotel" dropdown (StayEase Douala, Yaoundé, Kribi), disabled with a note when Administrator is selected; a small light blue (#EAF1FF) box "This role can access:" listing the permissions of the selected role with blue check icons (e.g. for Receptionist: Arrivals and departures, Check in / check out, Walk-in reservations, Room status, Extra services); Temporary password field with a "Generate" button and show/hide icon, with the hint "At least 8 characters, one uppercase, one number, one symbol"; and an "Active account" toggle. One validation error in red under Email: "This email is already used". Modal footer with "Cancel" (outline) and "Create account" (solid blue) buttons. Inter font, rounded inputs (8px), blue and white palette.

### 32. Audit logs

> Design an "Audit logs" page for the StayEase administrator: filters by date range, user, action type (Login, Reservation change, Account change, Hotel change) and hotel; a dense table with Timestamp, User, Role, Action, Target, Details, IP address; pagination and "Export CSV". Navy sidebar, blue and white, monospace font for timestamps and IDs.

### 33. Settings

> Design a "Settings" page for the StayEase administrator, with the "Settings" item highlighted in the sidebar, and sections in white cards: Booking rules (free cancellation deadline in hours = 48, cancellation fee %), Taxes (tax rate % = 19.25), Payment (deposit percentage = 30%, currency FCFA), and General (platform name, contact email, support phone). Each section has a "Save" button and a success toast. Navy sidebar, blue and white.

---

## Shared states (optional, good for the demo)

### 34. Access denied and error pages

> Design two small pages for StayEase in blue and white: (1) "403 – Access denied: you don't have permission to view this page" with an illustration of a locked door and a "Back to my dashboard" button; (2) "404 – Page not found" with a friendly hotel-key illustration and "Go home" button.

### 35. Mobile versions (responsive check)

> Design the mobile (390px wide) versions of the StayEase home search page, search results with a "Filters" bottom sheet, and the booking summary page, using the same blue and white style, hamburger menu, full-width blue buttons and stacked cards.
