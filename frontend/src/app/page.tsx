
"use client";

import { useEffect, useState } from "react";
import type { FormEvent } from "react";

type AccountRole = "candidate" | "employer" | "referrer";
type AuthMode = "login" | "register";

const sampleJobs = [
  {
    company: "TechNova",
    initials: "TN",
    role: "Frontend Developer",
    location: "Remote · Worldwide",
    type: "Full-time",
    salary: "$65k–$90k",
    tags: ["React", "TypeScript", "Next.js"],
    color: "blue",
  },
  {
    company: "CloudBridge",
    initials: "CB",
    role: "Backend Engineer",
    location: "London, UK · Hybrid",
    type: "Full-time",
    salary: "£55k–£75k",
    tags: ["C#", ".NET", "PostgreSQL"],
    color: "purple",
  },
  {
    company: "PixelWorks",
    initials: "PW",
    role: "UI/UX Designer",
    location: "Remote · Europe",
    type: "Contract",
    salary: "€45k–€60k",
    tags: ["Figma", "UI Design", "Prototyping"],
    color: "orange",
  },
];

const benefits = [
  {
    number: "01",
    title: "Verified opportunities",
    description:
      "Employer verification and job review help reduce fraudulent listings and give candidates more confidence.",
  },
  {
    number: "02",
    title: "Your career, your visibility",
    description:
      "Build a professional profile, showcase your skills and let relevant employers discover your potential.",
  },
  {
    number: "03",
    title: "Real conversations",
    description:
      "Connect with recruiters, ask questions and follow your application journey without jumping between platforms.",
  },
];

function Brand() {
  return (
    <a href="#" className="brand" aria-label="Worknect home">
      <span className="brand-symbol">W</span>
      <span>
        worknect<span className="brand-dot">.</span>
      </span>
    </a>
  );
}

function LoginModal({
  role,
  setRole,
  mode,
  setMode,
  onClose,
}: {
  role: AccountRole;
  setRole: (role: AccountRole) => void;
  mode: AuthMode;
  setMode: (mode: AuthMode) => void;
  onClose: () => void;
}) {
  const [message, setMessage] = useState("");

  const roleLabels: Record<AccountRole, string> = {
    candidate: "Candidate",
    employer: "Employer",
    referrer: "Employee / Referrer",
  };

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage(
      "The Worknect authentication service is not connected yet. Your account access will be available when the backend is implemented."
    );
  }

  return (
    <div
      className="auth-overlay"
      onMouseDown={(event) => {
        if (event.target === event.currentTarget) onClose();
      }}
    >
      <section
        className="auth-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="auth-title"
      >
        <button
          className="auth-close"
          type="button"
          onClick={onClose}
          aria-label="Close login window"
        >
          ×
        </button>

        <div className="auth-brand">
          <Brand />
        </div>

        <span className="section-kicker">YOUR NEXT CONNECTION STARTS HERE</span>
        <h2 id="auth-title">
          {mode === "login" ? "Welcome back." : "Join Worknect."}
        </h2>
        <p className="auth-description">
          {mode === "login"
            ? "Sign in to continue to your Worknect experience."
            : "Create your account and start building meaningful connections."}
        </p>

        <div className="auth-role-label">I want to continue as</div>
        <div className="auth-role-options">
          {(["candidate", "employer", "referrer"] as AccountRole[]).map(
            (item) => (
              <button
                key={item}
                type="button"
                className={`auth-role-option ${role === item ? "active" : ""}`}
                onClick={() => {
                  setRole(item);
                  setMessage("");
                }}
              >
                {roleLabels[item]}
              </button>
            )
          )}
        </div>

        <div className="auth-tabs">
          <button
            type="button"
            className={mode === "login" ? "active" : ""}
            onClick={() => {
              setMode("login");
              setMessage("");
            }}
          >
            Log in
          </button>
          <button
            type="button"
            className={mode === "register" ? "active" : ""}
            onClick={() => {
              setMode("register");
              setMessage("");
            }}
          >
            Create account
          </button>
        </div>

        <form className="auth-form" onSubmit={handleSubmit}>
          {mode === "register" && (
            <label>
              Full name
              <input
                type="text"
                name="name"
                placeholder="Your full name"
                autoComplete="name"
                required
              />
            </label>
          )}

          <label>
            Email address
            <input
              type="email"
              name="email"
              placeholder="you@example.com"
              autoComplete="email"
              required
            />
          </label>

          <label>
            Password
            <input
              type="password"
              name="password"
              placeholder="Enter your password"
              autoComplete={
                mode === "login" ? "current-password" : "new-password"
              }
              required
              minLength={8}
            />
          </label>

          <button className="button button-primary auth-submit" type="submit">
            {mode === "login" ? "Log in" : "Create account"}
            <span>→</span>
          </button>
        </form>

        {message && (
          <p className="auth-message" role="status">
            {message}
          </p>
        )}

        <p className="auth-privacy">
          By continuing, you agree to use Worknect responsibly and respect
          candidate and employer privacy.
        </p>
      </section>
    </div>
  );
}

export default function Home() {
  const [modalOpen, setModalOpen] = useState(false);
  const [accountRole, setAccountRole] = useState<AccountRole>("candidate");
  const [authMode, setAuthMode] = useState<AuthMode>("login");
  const [theme, setTheme] = useState<"light" | "dark">("light");
  const [jobRole, setJobRole] = useState("");
  const [jobLocation, setJobLocation] = useState("");

  function openAuth(role: AccountRole, mode: AuthMode = "login") {
    setAccountRole(role);
    setAuthMode(mode);
    setModalOpen(true);
  }

useEffect(() => {
  const savedTheme = localStorage.getItem("worknect-theme");

  if (savedTheme === "dark" || savedTheme === "light") {
    document.documentElement.dataset.theme = savedTheme;
  }
}, []);

  useEffect(() => {
    document.documentElement.dataset.theme = theme;
    localStorage.setItem("worknect-theme", theme);
  }, [theme]);

  useEffect(() => {
    const elements = document.querySelectorAll(".reveal");

    if (!("IntersectionObserver" in window)) {
      elements.forEach((element) => element.classList.add("is-visible"));
      return;
    }

    const observer = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (entry.isIntersecting) {
            entry.target.classList.add("is-visible");
            observer.unobserve(entry.target);
          }
        });
      },
      { threshold: 0.12 }
    );

    elements.forEach((element) => observer.observe(element));

    return () => observer.disconnect();
  }, []);

  useEffect(() => {
    if (!modalOpen) return;

    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === "Escape") setModalOpen(false);
    }

    window.addEventListener("keydown", handleKeyDown);

    return () => {
      document.body.style.overflow = previousOverflow;
      window.removeEventListener("keydown", handleKeyDown);
    };
  }, [modalOpen]);

  function handleSearch(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    openAuth("candidate");
  }

  return (
    <main>
      <header className="site-header">
        <div className="container nav-container">
          <Brand />

          <nav className="desktop-nav" aria-label="Main navigation">
            <a href="#jobs">Find jobs</a>
            <a href="#how-it-works">How it works</a>
            <a href="#trust">Why Worknect</a>
            <a href="#referrals">Referrals</a>
          </nav>

          <div className="nav-actions">
            <button
              className="theme-toggle"
              type="button"
              onClick={() =>
                setTheme((current) =>
                  current === "light" ? "dark" : "light"
                )
              }
              aria-label={`Switch to ${theme === "light" ? "dark" : "light"} mode`}
              title="Change theme"
            >
              {theme === "light" ? "☾" : "☀"}
            </button>

            <button
              className="login-link"
              type="button"
              onClick={() => openAuth("candidate")}
            >
              Log in
            </button>

            <button
              className="button button-dark nav-button"
              type="button"
              onClick={() => openAuth("candidate", "register")}
            >
              Get started <span>↗</span>
            </button>
          </div>
        </div>
      </header>

      <section className="hero">
        <div className="hero-glow hero-glow-one" />
        <div className="hero-glow hero-glow-two" />

        <div className="container hero-container">
          <div className="hero-copy">
            <div className="eyebrow">
              <span className="eyebrow-dot" />
              A better way to find your next opportunity
            </div>

            <h1>
              Your next chapter
              <br />
              starts <span>with a connection.</span>
            </h1>

            <p className="hero-description">
              Discover meaningful opportunities, connect with verified
              employers and move your career forward. Wherever you are.
            </p>

            <form className="search-panel" onSubmit={handleSearch}>
              <label className="search-field">
                <span className="field-icon">⌕</span>
                <span className="field-content">
                  <span className="field-label">What are you looking for?</span>
                  <input
                    type="text"
                    name="role"
                    placeholder="Job title or skill"
                    aria-label="Job title or skill"
                    value={jobRole}
                    onChange={(event) => setJobRole(event.target.value)}
                  />
                </span>
              </label>

              <span className="search-divider" />

              <label className="search-field location-field">
                <span className="field-icon">◎</span>
                <span className="field-content">
                  <span className="field-label">Where?</span>
                  <input
                    type="text"
                    name="location"
                    placeholder="City or Remote"
                    aria-label="Location"
                    value={jobLocation}
                    onChange={(event) => setJobLocation(event.target.value)}
                  />
                </span>
              </label>

              <button className="button button-primary search-button" type="submit">
                Search jobs <span>→</span>
              </button>
            </form>

            <div className="popular-searches">
              <span>Popular:</span>
              <button type="button" onClick={() => { setJobRole("Frontend Developer"); openAuth("candidate"); }}>Frontend Developer</button>
              <button type="button" onClick={() => { setJobLocation("Remote"); openAuth("candidate"); }}>Remote</button>
              <button type="button" onClick={() => { setJobRole("Entry-level"); openAuth("candidate"); }}>Entry-level</button>
            </div>
          </div>

          <div className="hero-visual" aria-label="Worknect opportunity illustration">
            <div className="visual-orbit orbit-one" />
            <div className="visual-orbit orbit-two" />

            <div className="visual-center">
              <div className="visual-center-icon">W</div>
              <span>Find your connection</span>
              <small>Talent meets opportunity</small>
            </div>

            <div className="floating-card card-top">
              <span className="floating-icon blue-icon">✦</span>
              <div>
                <strong>Better matches</strong>
                <small>Skills meet opportunity</small>
              </div>
            </div>

            <div className="floating-card card-bottom">
              <span className="floating-icon green-icon">✓</span>
              <div>
                <strong>Trust matters</strong>
                <small>Verification comes first</small>
              </div>
            </div>

            <div className="orbit-dot dot-one" />
            <div className="orbit-dot dot-two" />
            <div className="orbit-dot dot-three" />
          </div>
        </div>

        <div className="container hero-bottom">
          <span>BUILT AROUND PEOPLE, NOT PAYWALLS.</span>
          <span className="hero-bottom-line" />
          <span>Connecting talent. Creating opportunities.</span>
        </div>
      </section>

      <section className="jobs-section section-padding" id="jobs">
        <div className="container">
          <div className="section-heading reveal">
            <div>
              <span className="section-kicker">EXPLORE OPPORTUNITIES</span>
              <h2>Find work that <span>moves you.</span></h2>
              <p>Discover roles that match your skills, goals and ambitions.</p>
            </div>

            <button
              type="button"
              className="text-link"
              onClick={() => openAuth("candidate")}
            >
              Explore opportunities <span>→</span>
            </button>
          </div>

          <div className="job-grid">
            {sampleJobs.map((job, index) => (
              <article
                className="job-card reveal"
                key={job.role}
                style={{ transitionDelay: `${index * 100}ms` }}
              >
                <div className="job-card-top">
                  <div className={`company-logo ${job.color}`}>
                    {job.initials}
                  </div>
                  <span className="job-type">{job.type}</span>
                </div>

                <div className="job-details">
                  <span className="company-name">{job.company}</span>
                  <h3>{job.role}</h3>
                  <p className="job-location">◎ {job.location}</p>
                </div>

                <div className="job-tags">
                  {job.tags.map((tag) => (
                    <span key={tag}>{tag}</span>
                  ))}
                </div>

                <div className="job-card-bottom">
                  <div>
                    <strong>{job.salary}</strong>
                    <small>Indicative salary</small>
                  </div>
                  <button
                    type="button"
                    aria-label={`Explore ${job.role}`}
                    onClick={() => openAuth("candidate")}
                  >
                    ↗
                  </button>
                </div>
              </article>
            ))}
          </div>

          <p className="sample-note">
            Illustrative listings for the initial website preview. These are
            not live job vacancies.
          </p>
        </div>
      </section>

      <section className="response-section section-padding" id="response">
        <div className="container response-layout">
          <div className="response-intro reveal">
            <span className="section-kicker">A MORE ACCOUNTABLE HIRING EXPERIENCE</span>
            <h2>
              Your application deserves
              <span> an answer.</span>
            </h2>
            <p>
              Worknect is designed to encourage timely communication. Recruiters
              receive reminders when an application has not received a meaningful
              response.
            </p>
            <p className="response-note">
              Silence is not rejection. Your application will never be marked
              rejected simply because an employer did not respond.
            </p>
          </div>

          <div className="response-timeline reveal">
            <article className="response-step">
              <span className="response-hour">24</span>
              <div>
                <h3>First reminder</h3>
                <p>The recruiter is reminded to review your application.</p>
              </div>
            </article>
            <article className="response-step">
              <span className="response-hour">48</span>
              <div>
                <h3>Second reminder</h3>
                <p>A follow-up reminder is sent if there is still no meaningful response.</p>
              </div>
            </article>
            <article className="response-step">
              <span className="response-hour">72</span>
              <div>
                <h3>Final reminder</h3>
                <p>The final reminder is sent and the lack of response is recorded.</p>
              </div>
            </article>
            <div className="response-outcome">
              <strong>No Response from Employer</strong>
              <span>Recorded separately from rejection.</span>
            </div>
          </div>
        </div>
        <div className="container">
          <p className="sample-note">
            This is Worknect&apos;s planned response-accountability policy, not a
            guarantee that every employer will respond within 72 hours.
          </p>
        </div>
      </section>

      <section className="trust-section section-padding" id="trust">
        <div className="container trust-layout">
          <div className="trust-intro reveal">
            <span className="section-kicker">A DIFFERENT KIND OF JOB PLATFORM</span>
            <h2>
              Opportunity should be
              <span> open to everyone.</span>
            </h2>
            <p>
              Finding a job is already challenging. Worknect is being built
              around transparency, accessibility and meaningful connections.
            </p>
            <button
              type="button"
              className="button button-dark"
              onClick={() => openAuth("candidate", "register")}
            >
              Be part of Worknect <span>↗</span>
            </button>
          </div>

          <div className="benefit-list reveal">
            {benefits.map((benefit) => (
              <article className="benefit-item" key={benefit.number}>
                <span className="benefit-number">{benefit.number}</span>
                <div>
                  <h3>{benefit.title}</h3>
                  <p>{benefit.description}</p>
                </div>
                <span className="benefit-arrow">↗</span>
              </article>
            ))}
          </div>
        </div>
      </section>

      <section className="referral-section section-padding" id="referrals">
        <div className="container referral-layout">
          <div className="referral-copy reveal">
            <span className="section-kicker">WORKNECT REFERRALS</span>
            <h2>
              Good people know
              <span> good people.</span>
            </h2>
            <p>
              Your next opportunity might come from someone already working
              inside your dream company. Worknect helps candidates connect
              with employees who are open to making professional referrals.
            </p>
            <button
              type="button"
              className="button button-primary"
              onClick={() => openAuth("candidate", "register")}
            >
              Find referral opportunities <span>→</span>
            </button>
            <button
              type="button"
              className="referral-secondary"
              onClick={() => openAuth("referrer", "register")}
            >
              I work at a company and want to refer talent →
            </button>
          </div>

          <div className="referral-cards reveal">
            <article className="referral-card">
              <span className="referral-icon">01</span>
              <div>
                <h3>Discover candidates</h3>
                <p>Employees can explore candidates who have opted into referral discovery.</p>
              </div>
            </article>
            <article className="referral-card">
              <span className="referral-icon">02</span>
              <div>
                <h3>Connect with consent</h3>
                <p>Candidates decide whether to accept a referral request and share their details.</p>
              </div>
            </article>
            <article className="referral-card">
              <span className="referral-icon">03</span>
              <div>
                <h3>Make the referral</h3>
                <p>Employees can refer candidates through their company&apos;s internal process.</p>
              </div>
            </article>
            <article className="referral-card">
              <span className="referral-icon">04</span>
              <div>
                <h3>Track progress</h3>
                <p>Referral activity is tracked separately from ordinary job applications.</p>
              </div>
            </article>
          </div>
        </div>
        <div className="container">
          <p className="sample-note">
            Referrers are employees, not recruiters. Candidate visibility is
            opt-in, personal information is protected, and referrals never
            guarantee employment.
          </p>
        </div>
      </section>

      <section className="audience-section section-padding" id="how-it-works">
        <div className="container">
          <div className="audience-heading reveal">
            <span className="section-kicker">ONE PLATFORM, MULTIPLE CONNECTIONS</span>
            <h2>Built for every side of <span>opportunity.</span></h2>
          </div>

          <div className="audience-grid">
            <article className="audience-card candidate-card reveal">
              <span className="audience-label">FOR JOB SEEKERS</span>
              <div className="audience-art">↗</div>
              <h3>Your next opportunity is out there.</h3>
              <p>
                Create your profile, discover relevant roles and keep your
                applications moving.
              </p>
              <button
                type="button"
                className="audience-link"
                onClick={() => openAuth("candidate")}
              >
                Explore as a candidate <span>→</span>
              </button>
            </article>

            <article className="audience-card employer-card reveal">
              <span className="audience-label">FOR EMPLOYERS</span>
              <div className="audience-art employer-art">✳</div>
              <h3>Meet people who move you forward.</h3>
              <p>
                Discover talent, manage applications and build better
                connections with candidates.
              </p>
              <button
                type="button"
                className="audience-link"
                onClick={() => openAuth("employer")}
              >
                Explore as an employer <span>→</span>
              </button>
            </article>
          </div>
        </div>
      </section>

      <section className="closing-section">
        <div className="container closing-content reveal">
          <span className="section-kicker">THE FUTURE OF WORK STARTS HERE</span>
          <h2>
            Let&apos;s make the
            <br />
            <span>right connection.</span>
          </h2>
          <p>
            Worknect brings candidates, employers and employee referrers
            together to create a more transparent employment experience.
          </p>
          <div className="closing-actions">
            <button
              type="button"
              className="button button-light"
              onClick={() => openAuth("candidate", "register")}
            >
              Explore opportunities <span>→</span>
            </button>
            <button
              type="button"
              className="closing-secondary"
              onClick={() => openAuth("employer", "register")}
            >
              Join as an employer
            </button>
          </div>
        </div>
      </section>

      <footer className="site-footer">
        <div className="container footer-main">
          <div>
            <Brand />
            <p>Connecting talent. Creating opportunities.</p>
          </div>

          <div className="footer-links">
            <button type="button" onClick={() => openAuth("candidate")}>Find jobs</button>
            <button type="button" onClick={() => openAuth("employer")}>For employers</button>
            <a href="#trust">About Worknect</a>
            <a href="#referrals">Referrals</a>
            <a href="mailto:hello@worknect.com">Contact</a>
          </div>
        </div>

        <div className="container footer-bottom">
          <span>© 2026 Worknect. All rights reserved.</span>
          <span>Built around people, not paywalls.</span>
        </div>
      </footer>

      {modalOpen && (
        <LoginModal
          role={accountRole}
          setRole={setAccountRole}
          mode={authMode}
          setMode={setAuthMode}
          onClose={() => setModalOpen(false)}
        />
      )}
    </main>
  );
}
