# Prompts used with qwen-image-3.0-pro via `bl image edit`.
# Kept in the design folder so the effect images are reproducible.
COMMON = (
    "Cohesive redesign direction \u201cAurora Jewel\u201d: deep midnight-violet to royal-indigo atmospheric background "
    "with faint aurora glow, tiny star specks and soft nebula light; frosted-glass cards with thin luminous lavender "
    "borders, large rounded corners and subtle inner highlights; warm honey-gold gradient primary buttons; mint-cyan "
    "accent details; refined bold rounded display typography and clean readable sans-serif body text; generous "
    "spacing, crisp vector-like iconography, soft shadows and gentle 3D depth. High-end premium casual mobile game UI. "
    "Keep all original UI copy, numbers and their hierarchy exactly as in the reference screenshot; do not add new "
    "copy. Remove the small 'Development Build' debug overlay. No watermark, no device frame, straight-on UI, "
    "full-bleed vertical 9:16 composition with clean edges."
)

SCREENS = [
    ("02-level-success", "refs/level-success.png", (
        "Fully redesign this level-success popup and its dimmed arrow-puzzle board behind it. Turn the old popup into "
        "a luminous frosted-glass celebration card with a bright aurora-gold rim and a large faceted jewel-star "
        "emblem at the top. Keep the Success heading, reward amount, level/progress line, Claim button and board hint. "
        "Use reward chips in translucent glass, fine confetti sparks and golden particle glints. Make Claim a "
        "premium honey-gold pill button. The board stays visible but under a dark cinematic vignette."
    )),
    ("03-withdraw-main", "refs/withdraw-main.png", (
        "Redesign this Withdrawal page. Top: title Withdrawal, a compact Support pill at right and a back button at "
        "left. Then a prominent balance card, Withdrawal Method selector, email field, and a two-column grid of eight "
        "Withdrawal Tiers cards with their amounts, plus the Confirm button. Rework the whole page from purple/white "
        "into the dark Aurora Jewel theme: midnight-indigo background with aurora glow, frosted glass panels, luminous "
        "lavender hairline borders, honey-gold tier highlights, mint accent for the selected state and Confirm. Keep "
        "every field, button, label and number from the reference."
    )),
    ("04-withdraw-dropdown", "refs/withdraw-dropdown.png", (
        "Redesign the Withdrawal page with the payment-method dropdown open. Keep the full page context and the four "
        "payment-channel options with their brand icons; the selected PayPal row gets a mint-cyan glow outline and a "
        "subtle green-tinted glass fill. The dropdown is a floating frosted-glass sheet with rounded corners, soft "
        "shadow and clear row separation. Preserve the title, balance, fields, eight tier cards and Confirm button. "
        "Use the Aurora Jewel dark-indigo, lavender-glass, honey-gold and mint palette."
    )),
    ("05-withdraw-fee", "refs/withdraw-fee.png", (
        "Redesign this Platform Fee page: title Platform Fee, back button, amount chip, the three-step indicator "
        "(Application, Platform Fee, Arrival), explanatory copy and the OK button. Use a calm dark Aurora Jewel "
        "background with a luminous frosted-glass card, a gold amount capsule, a mint progress line and glass step "
        "circles with the active step glowing. Keep all wording and numbers from the reference; OK is a honey-gold "
        "pill at the bottom."
    )),
    ("06-withdraw-wait", "refs/withdraw-wait.png", (
        "Redesign this Waiting for Payment page. Keep the structure: top amount card with the big amount and the "
        "Time Remaining pill, a Select Payment Method card with the two channel rows and their icons (Debit Card, "
        "PayPal), the status hint and the bottom Pay Now button. Use a deep Aurora Jewel starfield, frosted-glass "
        "panels, gold amount typography, mint-cyan selected row outline, soft glowing countdown capsule. Make Pay Now "
        "the clear honey-gold primary action, pinned at the page bottom with the hint text just above it. Preserve all "
        "text, numbers and icons."
    )),
    ("07-withdraw-success", "refs/withdraw-success.png", (
        "Redesign this Request Submitted success dialog. Keep the heading Request Submitted, the sentence Your "
        "withdrawal request has been submitted successfully!, the subtext Please wait while we process it. and the "
        "OK button. Make the dialog a luxurious frosted-glass celebration card on a dark starry Aurora Jewel "
        "backdrop: large glowing faceted check-mark jewel, radiating gold light rays, fine sparkle particles, a mint "
        "halo, a honey-gold OK pill. Keep the underlying page dimmed and visible."
    )),
    ("08-support", "refs/support.png", (
        "Redesign this Support page: title Support, back button, Contact Support heading, Feedback text area, Email "
        "field, Submit feedback green CTA, divider, and Email us directly support@arrowsweep.win link. Use the "
        "Aurora Jewel dark-indigo starfield, frosted-glass form card, luminous lavender outlines, mint-cyan focus "
        "glow on the fields and a gold Submit feedback pill. Preserve all text and form values exactly."
    )),
    ("09-settings", "refs/settings.png", (
        "Redesign the Settings popup over the dimmed game board. Keep title Settings and the rows Music, Sound, "
        "Vibrate and Restart with their switches/buttons. Make it a centered frosted-glass modal with luminous "
        "lavender border, jewel-like teal toggles, a gold accent for the active states and a subtle glass highlight. "
        "Keep the underlying game screen visible and darkly vignetted. Use the Aurora Jewel palette."
    )),
    ("10-tasks", "refs/tasks.png", (
        "Redesign this Task Center page. Keep title Task Center, Daily Tasks heading, the task rows (Pass 1 levels "
        "1/1 Claim $75.00; Pass 3 levels 3/3 Claim $15.00) and any other visible task rows or navigation. Use dark "
        "Aurora Jewel indigo, glass cards with lavender borders, mint completed-state accents, gold reward chips and "
        "honey-gold Claim buttons. Preserve all copy and numbers."
    )),
    ("11-withdraw-guide", "refs/withdraw-guide.png", (
        "Redesign this milestone guidance dialog: MILESTONE REACHED, Amazing progress!, You've passed $500.00!, YOUR "
        "GAME BALANCE, $650.00, Take the next step with your rewards., Explore your withdrawal options!, the Go to "
        "Withdraw and Keep playing buttons and the footer note. Make it an aspirational Aurora Jewel glass card: "
        "aurora ribbons, a glowing trophy-star, gold balance numbers, a bright gold Go to Withdraw CTA and a quiet "
        "glass Keep playing button. Keep the dimmed game background behind."
    )),
    ("12-payment-retention", "refs/payment-retention.png", (
        "Redesign this payment-retention page: KEEP YOUR PROGRESS GOING, A fresh try, a new chance, YOUR WITHDRAWAL "
        "AMOUNT, $500.00, This payment didn't go through., Your game balance is unchanged., You can take the next "
        "step when you're ready., Review your payment details or choose another method, then try again., Review "
        "Payment Options, Not now, and the hint above Pay Now. Use the Aurora Jewel night-violet background with "
        "frosted glass cards, a warm gold amount chip, mint-cyan primary glow for Review Payment Options and a "
        "secondary ghost button for Not now. Preserve all wording and numbers."
    )),
]
