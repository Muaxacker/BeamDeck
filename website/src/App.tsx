import { useState } from 'react';
import {
  ChevronDown,
  Download,
  ExternalLink,
  FileText,
  GalleryVerticalEnd,
  Heart,
  Layers,
  Monitor,
  MousePointer2,
  QrCode,
  ShieldCheck,
  Smartphone,
  Volume2,
  Wifi
} from 'lucide-react';

const RELEASES_URL = 'https://github.com/Muaxacker/BeamDeck/releases/latest';
const WIN_DOWNLOAD = `${RELEASES_URL}/download/BeamDeck-Setup.exe`;
const APK_DOWNLOAD = `${RELEASES_URL}/download/BeamDeck.apk`;
const GITHUB_URL = 'https://github.com/Muaxacker/BeamDeck';
const SPONSORS_URL = 'https://github.com/sponsors/Muaxacker';

const SHOWCASE_TABS = [
  {
    id: 'notes',
    label: 'Notes & Remote',
    image: '/screenshots/04-mobile-notes.png',
    caption: 'Read your speaker notes with A− / A+ font scaling, elapsed timer, and large thumb-zone slide controls.'
  },
  {
    id: 'layouts',
    label: '7 Layouts',
    image: '/screenshots/05-mobile-layouts.png',
    caption: 'Switch between Remote, Notes, Current Slide, Current + Notes, Next + Notes, Current + Next, and All-in-One.'
  },
  {
    id: 'previews',
    label: 'Slide Previews',
    image: '/screenshots/06-mobile-previews.png',
    caption: 'Browse all slide thumbnails in a slide-over drawer and tap any slide to jump straight to it.'
  },
  {
    id: 'laser',
    label: 'Laser Pointer',
    image: '/screenshots/07-mobile-laser.png',
    caption: 'Control a glowing red laser dot on your presentation screen with adjustable size, sensitivity, and tap-to-click.'
  },
  {
    id: 'desktop',
    label: 'Desktop QR',
    image: '/screenshots/01-desktop-qr.png',
    caption: 'Auto-opens on your Windows tray with one-click Private Firewall setup and instant QR code pairing.'
  }
];

const FAQS = [
  {
    q: 'Where does my presentation data go?',
    a: 'Nowhere. Your slides, speaker notes, and preview thumbnails stay strictly on your Windows PC and are served only to the paired phone over your local Wi-Fi or hotspot. There is no cloud server and no account.'
  },
  {
    q: 'Does BeamDeck work without internet?',
    a: 'Yes. Turn on your phone’s Mobile Hotspot (even with mobile data off) or use Bluetooth Tethering, connect your PC to it, and scan the QR code. Everything runs 100% offline.'
  },
  {
    q: 'Do I have to install an app on my phone?',
    a: 'It’s optional. You can scan the QR code with your phone’s camera and control everything straight from Chrome/Safari, or install the BeamDeck Android APK for a live in-app QR scanner and hardware volume-button slide control.'
  },
  {
    q: 'Does it work with PDFs, Google Slides, or Canva?',
    a: 'Yes. When Microsoft PowerPoint isn’t open, BeamDeck automatically switches to Universal Keyboard Mode (arrow keys, F5, Esc, Home, Blank Screen) plus the glowing laser pointer.'
  },
  {
    q: 'Why does Windows SmartScreen or Chrome warn when downloading?',
    a: 'Open-source indie executables that aren’t signed with an expensive commercial EV certificate trigger a one-time SmartScreen prompt. Click “More info → Run anyway” and verify the file hash against SHA256SUMS.txt on GitHub Releases.'
  },
  {
    q: 'How do updates work?',
    a: 'BeamDeck Desktop checks GitHub Releases automatically, verifies the SHA-256 checksum, and updates in place. The Android APK is signed with a consistent release key so updates install right over the existing app.'
  }
];

export default function App() {
  const [activeTab, setActiveTab] = useState(SHOWCASE_TABS[0]);
  const [openFaq, setOpenFaq] = useState<number | null>(0);

  return (
    <div className="min-h-screen bg-[#0D0606] text-[#F5F5F5]">
      {/* Floating Pill Navbar */}
      <header className="fixed top-4 inset-x-0 z-50 px-4">
        <nav className="max-w-4xl mx-auto rounded-full bg-[#190B0B]/85 backdrop-blur-xl border border-white/10 px-4 py-2.5 flex items-center justify-between shadow-2xl">
          <a href="#" className="flex items-center gap-2.5 font-semibold tracking-tight">
            <img src="/icon.svg" alt="BeamDeck" className="w-7 h-7 rounded-lg" />
            <span>BeamDeck</span>
          </a>

          <div className="hidden md:flex items-center gap-6 text-sm text-[#D0BEBE]">
            <a href="#features" className="hover:text-white transition">Features</a>
            <a href="#pairing" className="hover:text-white transition">Pairing</a>
            <a href="#sync" className="hover:text-white transition">Phone &amp; PC</a>
            <a href="#showcase" className="hover:text-white transition">Screens</a>
            <a href="#faq" className="hover:text-white transition">Questions</a>
          </div>

          <a
            href="#download"
            className="px-4 py-1.5 rounded-full bg-[#FF5733] text-[#120707] text-sm font-semibold hover:brightness-110 transition"
          >
            Download
          </a>
        </nav>
      </header>

      {/* Hero Section */}
      <section className="relative overflow-hidden pt-32 pb-20 px-4 bg-[radial-gradient(ellipse_at_top,_#7A1E14_0%,_#380D0B_45%,_#0D0606_85%)]">
        <div className="max-w-4xl mx-auto text-center space-y-6">
          <div className="inline-flex items-center gap-2 px-3.5 py-1 rounded-full bg-white/10 border border-white/15 text-xs text-[#FFD6CE]">
            <span className="w-2 h-2 rounded-full bg-[#FF5733]" />
            Open Source (MIT) • Zero Paywalls • Local Wi-Fi
          </div>

          <h1 className="text-4xl sm:text-6xl font-bold tracking-tight leading-[1.08]">
            Your phone, your stage remote.
            <br />
            <span className="text-[#FF8A70]">Zero subscriptions.</span>
          </h1>

          <p className="max-w-2xl mx-auto text-base sm:text-lg text-[#E4D4D4]">
            BeamDeck connects your phone and Windows PC over your local network with one QR scan—giving you speaker notes, live slide previews, and a glowing red laser pointer.
          </p>

          <div id="download" className="flex flex-wrap items-center justify-center gap-3 pt-2">
            <a
              href={WIN_DOWNLOAD}
              className="inline-flex items-center gap-2.5 px-6 py-3.5 rounded-full bg-white text-[#120707] font-semibold text-sm hover:bg-[#F5E6E3] transition shadow-xl"
            >
              <Monitor className="w-4 h-4 text-[#FF5733]" />
              Get it for Windows
            </a>
            <a
              href={APK_DOWNLOAD}
              className="inline-flex items-center gap-2.5 px-6 py-3.5 rounded-full bg-white/15 border border-white/20 text-white font-semibold text-sm hover:bg-white/20 transition backdrop-blur"
            >
              <Smartphone className="w-4 h-4 text-[#FF8A70]" />
              Get it for Android
            </a>
          </div>

          <p className="text-xs text-[#C7B3B3]">
            Free forever. No account. No .NET runtime install required on Windows 10/11.
          </p>

          {/* Overlapping Desktop + Mobile Showcase */}
          <div className="relative max-w-3xl mx-auto pt-10 flex flex-col md:flex-row items-center justify-center gap-6">
            <div className="rounded-3xl bg-[#160A0A]/90 border border-white/15 p-3 shadow-2xl w-full max-w-xs">
              <img
                src="/screenshots/01-desktop-qr.png"
                alt="BeamDeck Desktop QR Pairing"
                className="rounded-2xl w-full"
              />
            </div>
            <div className="rounded-[2.2rem] bg-[#160A0A] border-4 border-white/15 p-2 shadow-2xl w-64 md:-ml-10 md:mt-8">
              <img
                src="/screenshots/04-mobile-notes.png"
                alt="BeamDeck Mobile Remote with Speaker Notes"
                className="rounded-[1.7rem] w-full"
              />
            </div>
          </div>
        </div>
      </section>

      {/* Bento Feature Grid */}
      <section id="features" className="py-20 px-4 max-w-5xl mx-auto space-y-10">
        <div className="space-y-2">
          <h2 className="text-3xl sm:text-4xl font-bold tracking-tight">Everything you need on stage</h2>
          <p className="text-[#A89999] text-base">
            Every “Pro” remote feature unlocked out of the box—built for classrooms, talks, and meetings.
          </p>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          {/* Wide Hero Card */}
          <div className="md:col-span-2 rounded-3xl bg-gradient-to-br from-[#6B1D14] to-[#2C0B0A] border border-white/10 p-7 flex flex-col sm:flex-row items-start sm:items-center justify-between gap-6">
            <div className="space-y-2 max-w-xl">
              <span className="text-xs uppercase tracking-wider text-[#FFB4A2] font-semibold">Instant Pairing</span>
              <h3 className="text-2xl font-bold">Scan once and present</h3>
              <p className="text-sm text-[#EAD6D2]">
                Works over Wi-Fi, your phone’s Mobile Hotspot (even offline), or Bluetooth Tethering. No manual IP typing or cloud sign-in.
              </p>
            </div>
            <div className="w-16 h-16 rounded-2xl bg-[#FF5733] text-[#120707] flex items-center justify-center shrink-0 shadow-lg">
              <QrCode className="w-9 h-9" />
            </div>
          </div>

          <div className="rounded-3xl bg-gradient-to-br from-[#2B1218] to-[#170A0D] border border-white/10 p-6 space-y-3">
            <FileText className="w-8 h-8 text-[#FF5733]" />
            <h3 className="text-xl font-bold">Speaker notes with A− / A+</h3>
            <p className="text-sm text-[#B8A5A5]">
              Read your private PowerPoint notes in high-contrast dark mode with adjustable font size and a live presentation timer.
            </p>
          </div>

          <div className="rounded-3xl bg-gradient-to-br from-[#172226] to-[#0D1316] border border-white/10 p-6 space-y-3">
            <GalleryVerticalEnd className="w-8 h-8 text-[#5CE1E6]" />
            <h3 className="text-xl font-bold">Slide previews &amp; jump</h3>
            <p className="text-sm text-[#A5B8BC]">
              Open the slide previews drawer to inspect thumbnails of your deck and jump directly to any slide in one tap.
            </p>
          </div>

          <div className="rounded-3xl bg-gradient-to-br from-[#34160E] to-[#1A0B07] border border-white/10 p-6 space-y-3">
            <MousePointer2 className="w-8 h-8 text-[#FF5733]" />
            <h3 className="text-xl font-bold">Glowing red laser pointer</h3>
            <p className="text-sm text-[#C4A8A0]">
              Drag across your phone’s touchpad to steer a smooth red laser dot on screen, with adjustable size, sensitivity, left-click, and right-click.
            </p>
          </div>

          <div className="rounded-3xl bg-gradient-to-br from-[#22162E] to-[#120B19] border border-white/10 p-6 space-y-3">
            <Volume2 className="w-8 h-8 text-[#C084FC]" />
            <h3 className="text-xl font-bold">Hardware volume navigation</h3>
            <p className="text-sm text-[#B5A5C4]">
              In the Android app, press Volume Down / Volume Up to advance or go back during an active slideshow—without looking at your screen.
            </p>
          </div>
        </div>
      </section>

      {/* 3-Step Pairing Band */}
      <section
        id="pairing"
        className="py-20 px-4 bg-[radial-gradient(ellipse_at_center,_#4B1411_0%,_#1A0909_70%,_#0D0606_100%)] border-y border-white/5"
      >
        <div className="max-w-4xl mx-auto space-y-10">
          <div className="space-y-2">
            <h2 className="text-3xl sm:text-4xl font-bold tracking-tight">
              Three steps to the stage.
              <br />
              <span className="text-[#FF8A70]">No accounts. No cables.</span>
            </h2>
          </div>

          <div className="space-y-3">
            {[
              ['1. Open BeamDeck on Windows', 'Double-click BeamDeck — the QR code opens automatically and configures Private Firewall rules on install.'],
              ['2. Scan the QR code from your phone', 'Use the BeamDeck Android app’s live scanner or your phone’s built-in camera (zero browser SSL warnings).'],
              ['3. Present with confidence', 'Keep your screen awake, feel haptic confirmation on every slide, and use the laser pointer whenever you need it.']
            ].map(([title, desc]) => (
              <div key={title} className="rounded-2xl bg-white/5 border border-white/10 px-5 py-4">
                <p className="font-semibold text-sm">{title}</p>
                <p className="text-xs text-[#C8B5B5] mt-1">{desc}</p>
              </div>
            ))}
          </div>

          <div className="flex justify-center pt-2">
            <div className="rounded-[2.2rem] bg-[#160A0A] border-4 border-white/15 p-2 shadow-2xl w-64">
              <img
                src="/screenshots/03-mobile-ready.png"
                alt="BeamDeck Ready to Present"
                className="rounded-[1.7rem] w-full"
              />
            </div>
          </div>
        </div>
      </section>

      {/* Phone & PC Sync Section */}
      <section id="sync" className="py-20 px-4 max-w-4xl mx-auto space-y-8">
        <div className="space-y-2">
          <h2 className="text-3xl sm:text-4xl font-bold tracking-tight">Your phone, live on your PC</h2>
          <p className="text-[#A89999]">
            Built on a dedicated Windows COM STA pipeline and serialized WebSockets—never drops frames or locks up PowerPoint.
          </p>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
          <div className="rounded-2xl bg-[#180C0C] border border-white/10 p-5 space-y-2">
            <Wifi className="w-5 h-5 text-[#FF5733]" />
            <h3 className="font-semibold text-sm">Sub-10ms LAN sync</h3>
            <p className="text-xs text-[#A89999]">Direct WebSocket connection over your local network with command acknowledgements.</p>
          </div>
          <div className="rounded-2xl bg-[#180C0C] border border-white/10 p-5 space-y-2">
            <Layers className="w-5 h-5 text-[#FF5733]" />
            <h3 className="font-semibold text-sm">Universal fallback</h3>
            <p className="text-xs text-[#A89999]">No PowerPoint? Automatically controls PDFs, Google Slides, and Canva via keyboard keys.</p>
          </div>
          <div className="rounded-2xl bg-[#180C0C] border border-white/10 p-5 space-y-2">
            <ShieldCheck className="w-5 h-5 text-[#FF5733]" />
            <h3 className="font-semibold text-sm">Nothing leaves your network</h3>
            <p className="text-xs text-[#A89999]">128-bit pairing token, one-click token rotation, and SHA-256 verified desktop updates.</p>
          </div>
        </div>
      </section>

      {/* Interactive Tabbed Screen Showcase */}
      <section id="showcase" className="py-20 px-4 max-w-4xl mx-auto space-y-8">
        <div className="space-y-2">
          <h2 className="text-3xl sm:text-4xl font-bold tracking-tight">See every screen in detail</h2>
          <p className="text-[#A89999]">Click any view below to inspect the real BeamDeck interface.</p>
        </div>

        <div className="flex flex-wrap gap-2">
          {SHOWCASE_TABS.map((t) => (
            <button
              key={t.id}
              onClick={() => setActiveTab(t)}
              className={`px-4 py-2 rounded-full text-xs font-semibold transition cursor-pointer ${
                activeTab.id === t.id
                  ? 'bg-[#FF5733] text-[#120707]'
                  : 'bg-[#1B0E0E] text-[#C8B5B5] border border-white/10 hover:bg-[#2A1515]'
              }`}
            >
              {t.label}
            </button>
          ))}
        </div>

        <div className="rounded-3xl bg-[#160A0A] border border-white/10 p-6 sm:p-8 flex flex-col md:flex-row items-center gap-8">
          <div className="w-64 shrink-0 rounded-[2rem] bg-[#0D0606] border-2 border-white/10 p-2 shadow-2xl">
            <img src={activeTab.image} alt={activeTab.label} className="rounded-[1.5rem] w-full" />
          </div>
          <div className="space-y-3 text-center md:text-left">
            <span className="text-xs uppercase tracking-wider text-[#FF5733] font-semibold">
              {activeTab.label}
            </span>
            <h3 className="text-2xl font-bold">{activeTab.label}</h3>
            <p className="text-sm text-[#C8B5B5] leading-relaxed">{activeTab.caption}</p>
          </div>
        </div>
      </section>

      {/* FAQ Accordion */}
      <section id="faq" className="py-20 px-4 max-w-3xl mx-auto space-y-6">
        <h2 className="text-3xl font-bold tracking-tight">Straight answers</h2>
        <div className="space-y-2.5">
          {FAQS.map((item, idx) => {
            const isOpen = openFaq === idx;
            return (
              <div key={item.q} className="rounded-2xl bg-[#170B0B] border border-white/10 overflow-hidden">
                <button
                  onClick={() => setOpenFaq(isOpen ? null : idx)}
                  className="w-full flex items-center justify-between px-5 py-4 text-left text-sm font-medium cursor-pointer hover:bg-white/5"
                >
                  <span>{item.q}</span>
                  <ChevronDown className={`w-4 h-4 text-[#A89999] transition-transform ${isOpen ? 'rotate-180' : ''}`} />
                </button>
                {isOpen && (
                  <div className="px-5 pb-4 text-xs text-[#B8A5A5] leading-relaxed border-t border-white/5 pt-3">
                    {item.a}
                  </div>
                )}
              </div>
            );
          })}
        </div>
      </section>

      {/* Final CTA */}
      <section className="py-20 px-4 bg-[radial-gradient(ellipse_at_bottom,_#6B1D14_0%,_#0D0606_75%)] text-center">
        <div className="max-w-xl mx-auto space-y-6">
          <img src="/icon.svg" alt="BeamDeck" className="w-16 h-16 mx-auto rounded-2xl shadow-xl" />
          <h2 className="text-3xl sm:text-4xl font-bold">Ready for your next talk.</h2>
          <p className="text-sm text-[#D8C4C4]">
            Install on Windows in seconds, scan with your phone, and own the room.
          </p>
          <div className="flex flex-wrap items-center justify-center gap-3">
            <a
              href={WIN_DOWNLOAD}
              className="inline-flex items-center gap-2 px-6 py-3 rounded-full bg-white text-[#120707] font-semibold text-sm hover:bg-[#F5E6E3] transition"
            >
              <Download className="w-4 h-4 text-[#FF5733]" />
              Windows Installer
            </a>
            <a
              href={APK_DOWNLOAD}
              className="inline-flex items-center gap-2 px-6 py-3 rounded-full bg-white/15 border border-white/20 text-white font-semibold text-sm hover:bg-white/20 transition"
            >
              <Smartphone className="w-4 h-4 text-[#FF8A70]" />
              Android APK
            </a>
          </div>
        </div>
      </section>

      {/* Footer */}
      <footer className="border-t border-white/10 py-8 px-4 text-xs text-[#A89999]">
        <div className="max-w-5xl mx-auto flex flex-col sm:flex-row items-center justify-between gap-4">
          <div className="flex items-center gap-2">
            <img src="/icon.svg" alt="BeamDeck" className="w-5 h-5 rounded" />
            <span className="font-semibold text-white">BeamDeck</span>
            <span>• MIT Open Source</span>
          </div>
          <div className="flex items-center gap-5">
            <a href={GITHUB_URL} target="_blank" rel="noreferrer" className="inline-flex items-center gap-1 hover:text-white">
              GitHub <ExternalLink className="w-3 h-3" />
            </a>
            <a href={RELEASES_URL} target="_blank" rel="noreferrer" className="hover:text-white">
              Releases
            </a>
            <a href={SPONSORS_URL} target="_blank" rel="noreferrer" className="inline-flex items-center gap-1 text-[#FF8A70] hover:text-white">
              <Heart className="w-3 h-3" /> Sponsor
            </a>
          </div>
        </div>
      </footer>
    </div>
  );
}
