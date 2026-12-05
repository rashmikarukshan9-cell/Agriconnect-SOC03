<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="AgriConnect.WebForms._Default" %>
<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>AgriConnect | Smart Agricultural Platform &amp; Advisory</title>
    <style>
        :root {
            --forest-dark: #1b3620;
            --forest-mid: #2c5832;
            --leaf-accent: #4c8b38;
            --earth-gold: #c89438;
            --cream-bg: #f6f8f3;
            --card-bg: #ffffff;
            --text-dark: #1d281f;
            --text-muted: #536256;
            --border-soft: #dbe3d7;
        }

- {
            box-sizing: border-box;
            margin: 0;
            padding: 0;
        }

        html {
            scroll-behavior: smooth;
        }

        body {
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            background-color: var(--cream-bg);
            color: var(--text-dark);
            line-height: 1.65;
        }

        /* Top Navigation Bar */
        .topbar {
            background-color: var(--forest-dark);
            color: #ffffff;
            position: sticky;
            top: 0;
            z-index: 1000;
            box-shadow: 0 2px 12px rgba(0, 0, 0, 0.16);
        }

        .topbar-inner {
            max-width: 1240px;
            margin: 0 auto;
            padding: 14px 24px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            flex-wrap: wrap;
            gap: 16px;
        }
        .brand-logo-only {
            display: inline-flex;
            align-items: center;
            overflow: hidden;
        }

        .brand-logo-img {
            width: 52px;
            height: 52px;
            border-radius: 10px;
            object-fit: cover;
            background-color: #ffffff;
            padding: 0;
            border: 1px solid rgba(255, 255, 255, 0.35);
            transform: scale(1.28);
            display: block;
        }

        .brand {
            display: flex;
            flex-direction: column;
            text-decoration: none;
            color: #ffffff;
        }

        .brand-title {
            font-size: 1.4rem;
            font-weight: 700;
            letter-spacing: 0.4px;
        }

        .brand-sub {
            font-size: 0.72rem;
            text-transform: uppercase;
            letter-spacing: 1.8px;
            color: #c5dec1;
        }

        .nav-links {
            display: flex;
            align-items: center;
            gap: 16px;
            flex-wrap: wrap;
        }

        .nav-links a {
            color: #eaf3e8;
            text-decoration: none;
            font-size: 0.94rem;
            font-weight: 500;
            transition: color 0.2s ease;
        }

        .nav-links a:hover {
            color: #f4c86a;
        }

        .btn-register {
            background-color: rgba(255, 255, 255, 0.12);
            border: 1px solid rgba(255, 255, 255, 0.3);
            padding: 7px 14px;
            border-radius: 6px;
        }

        .btn-login {
            background-color: var(--leaf-accent);
            color: #ffffff !important;
            padding: 8px 16px;
            border-radius: 6px;
            font-weight: 600 !important;
        }

        .btn-login:hover {
            background-color: #3c712b;
        }

        /* Hero Banner with Local Folder Image */
        .hero {
            background: url('<%= ResolveUrl("~/Images/hero-banner.jpg") %>') center center / cover no-repeat;
            background-color: var(--forest-mid);
            color: #ffffff;
            padding: 78px 24px;
        }

        .hero-inner {
            max-width: 1240px;
            margin: 0 auto;
            display: grid;
            grid-template-columns: 1.45fr 1fr;
            gap: 32px;
            align-items: center;
        }

        .hero-content {
            background: rgba(16, 33, 19, 0.65);
            padding: 26px;
            border-radius: 12px;
        }

        .hero h1 {
            font-size: 2.35rem;
            line-height: 1.2;
            margin-bottom: 14px;
        }

        .hero p {
            font-size: 1.02rem;
            color: #eef6ec;
            margin-bottom: 24px;
            max-width: 630px;
        }

        .hero-actions {
            display: flex;
            gap: 12px;
            flex-wrap: wrap;
        }

        .btn-primary {
            background-color: var(--earth-gold);
            color: #182319;
            text-decoration: none;
            padding: 11px 22px;
            border-radius: 6px;
            font-weight: 700;
            font-size: 0.95rem;
        }

        .btn-outline {
            border: 1px solid rgba(255, 255, 255, 0.75);
            background: rgba(0, 0, 0, 0.25);
            color: #ffffff;
            text-decoration: none;
            padding: 11px 22px;
            border-radius: 6px;
            font-weight: 600;
            font-size: 0.95rem;
        }

        .hero-panel {
            background: rgba(16, 33, 19, 0.78);
            border: 1px solid rgba(255, 255, 255, 0.18);
            border-radius: 12px;
            padding: 24px;
        }

        .hero-panel h3 {
            font-size: 1.05rem;
            margin-bottom: 14px;
            color: #f4c86a;
            border-bottom: 1px solid rgba(255, 255, 255, 0.15);
            padding-bottom: 8px;
        }

        .quick-list {
            list-style: none;
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 10px;
        }

        .quick-list a {
            color: #eef6ec;
            text-decoration: none;
            font-size: 0.9rem;
            display: block;
            padding: 7px 10px;
            border-radius: 5px;
            background: rgba(255, 255, 255, 0.08);
        }

        .quick-list a:hover {
            background: rgba(255, 255, 255, 0.18);
        }

        /* Section Layout */
        .section {
            max-width: 1240px;
            margin: 0 auto;
            padding: 58px 24px;
        }

        .section-header {
            margin-bottom: 28px;
        }

        .section-tag {
            color: var(--leaf-accent);
            font-weight: 700;
            font-size: 0.82rem;
            text-transform: uppercase;
            letter-spacing: 1.3px;
        }

        .section-header h2 {
            font-size: 1.85rem;
            color: var(--forest-dark);
            margin-top: 4px;
        }

        .section-header p {
            color: var(--text-muted);
            margin-top: 6px;
            max-width: 740px;
        }

        /* Directory Grid */
        .directory-grid {
            display: grid;
            grid-template-columns: repeat(4, 1fr);
            gap: 24px;
            background: var(--card-bg);
            border: 1px solid var(--border-soft);
            border-radius: 10px;
            padding: 28px;
            box-shadow: 0 4px 16px rgba(27, 54, 32, 0.05);
        }

        .dir-col h3 {
            font-size: 1.05rem;
            color: var(--forest-dark);
            padding-bottom: 8px;
            margin-bottom: 12px;
            border-bottom: 2px solid var(--leaf-accent);
        }

        .dir-col ul {
            list-style: none;
        }

        .dir-col li {
            margin-bottom: 8px;
            font-size: 0.92rem;
            color: var(--text-muted);
        }

        .dir-col li a {
            color: var(--text-dark);
            text-decoration: none;
        }

        .dir-col li a:hover {
            color: var(--leaf-accent);
            text-decoration: underline;
        }

        /* About Cards */
        .cards-3 {
            display: grid;
            grid-template-columns: repeat(3, 1fr);
            gap: 22px;
        }

        .card {
            background: var(--card-bg);
            border: 1px solid var(--border-soft);
            border-radius: 10px;
            padding: 24px;
            box-shadow: 0 3px 12px rgba(27, 54, 32, 0.04);
        }

        .card h3 {
            color: var(--forest-dark);
            font-size: 1.15rem;
            margin-bottom: 8px;
        }

        .card p {
            color: var(--text-muted);
            font-size: 0.94rem;
        }

        /* FAQ Accordion */
        .faq-list {
            display: flex;
            flex-direction: column;
            gap: 12px;
        }

        .faq-item {
            background: var(--card-bg);
            border: 1px solid var(--border-soft);
            border-radius: 8px;
            overflow: hidden;
        }

        .faq-item summary {
            list-style: none;
            cursor: pointer;
            padding: 16px 20px;
            font-weight: 600;
            color: var(--forest-dark);
            display: flex;
            justify-content: space-between;
            align-items: center;
        }

        .faq-item summary::-webkit-details-marker {
            display: none;
        }

        .faq-item summary::after {
            content: "+";
            font-size: 1.3rem;
            color: var(--leaf-accent);
            font-weight: 700;
        }

        .faq-item[open] summary::after {
            content: "−";
        }

        .faq-answer {
            padding: 12px 20px 18px 20px;
            color: var(--text-muted);
            font-size: 0.94rem;
            border-top: 1px solid #eef2ec;
        }

        /* Contact Details */
        .contact-item {
            margin-top: 12px;
            font-size: 0.95rem;
            color: var(--text-muted);
        }

        .contact-item strong {
            color: var(--forest-dark);
        }

        /* Footer */
        .footer {
            background-color: var(--forest-dark);
            color: #d9e7d6;
            padding: 36px 24px;
            margin-top: 24px;
        }

        .footer-inner {
            max-width: 1240px;
            margin: 0 auto;
            display: flex;
            flex-wrap: wrap;
            justify-content: space-between;
            align-items: center;
            gap: 16px;
            font-size: 0.88rem;
        }

        .footer-links a {
            color: #d9e7d6;
            text-decoration: none;
            margin-left: 16px;
        }

        .footer-links a:hover {
            text-decoration: underline;
        }

        @media (max-width: 960px) {
            .hero-inner, .cards-3 {
                grid-template-columns: 1fr;
            }
            .directory-grid {
                grid-template-columns: repeat(2, 1fr);
            }
        }

        @media (max-width: 600px) {
            .directory-grid, .quick-list {
                grid-template-columns: 1fr;
            }
            .hero h1 {
                font-size: 1.85rem;
            }
        }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <!-- Top Navigation -->
        <header class="topbar">
            <div class="topbar-inner">
                <a href="#top" class="brand brand-logo-only">
    <img src='<%= ResolveUrl("~/Images/LOGO.png") %>' alt="AgriConnect Logo" class="brand-logo-img" />
</a>
                <a href="#top" class="brand">
                    <span class="brand-title">AgriConnect</span>
                    <span class="brand-sub">Agricultural Supply &amp; Advisory Network</span>
                </a>
                <nav class="nav-links">
                    <a href="#about">About Us</a>
                    <a href="#solutions">Solutions</a>
                    <a href="#faq">FAQ</a>
                    <a href="#contact">Contact</a>
                    <a href="Marketplace.aspx">Marketplace</a>
                    <a href="Marketplace.aspx#feedback">Feedback</a>
                    <a href="Register.aspx" class="btn-register">Register</a>
                    <a href="Login.aspx" class="btn-login">Login</a>
                </nav>
            </div>
        </header>

        <!-- Hero Section -->
        <section id="top" class="hero">
            <div class="hero-inner">
                <div class="hero-content">
                    <h1>Connecting Sri Lankan Farmers with Trusted Agricultural Inputs &amp; Support</h1>
                    <p>
                        AgriConnect bridges farmers, verified input suppliers, and agricultural officers through
                        transparent supply requests, reviewed quotations, and reliable advisory services.
                    </p>
                    <div class="hero-actions">
                        <a href="Marketplace.aspx" class="btn-primary">Marketplace</a>
                        <a href="Marketplace.aspx#feedback" class="btn-outline">Feedback</a>
                    </div>
                </div>

                <div class="hero-panel">
                    <h3>Quick Directory</h3>
                    <ul class="quick-list">
                        <li><a href="#about">About AgriConnect</a></li>
                        <li><a href="#solutions">Crop &amp; Input Solutions</a></li>
                        <li><a href="Marketplace.aspx">Marketplace</a></li>
                        <li><a href="Marketplace.aspx#feedback">Feedback</a></li>
                        <li><a href="#faq">FAQ &amp; Answers</a></li>
                        <li><a href="#contact">Contact Support</a></li>
                    </ul>
                </div>
            </div>
        </section>

        <!-- Structured Agriculture Directory -->
        <section id="solutions" class="section">
            <div class="section-header">
                <span class="section-tag">Agriculture Directory</span>
                <h2>Crop Solutions, Inputs &amp; Platform Services</h2>
                <p>Structured overview of agricultural categories, input supplies, and end-to-end digital coordination.</p>
            </div>

            <div class="directory-grid">
                <div class="dir-col">
                    <h3>About Us</h3>
                    <ul>
                        <li><a href="#about">Platform Mission</a></li>
                        <li><a href="#about">Farmer &amp; Supplier Ecosystem</a></li>
                        <li><a href="#about">Officer Verification Standards</a></li>
                        <li><a href="#faq">Workflow &amp; Governance</a></li>
                        <li><a href="#contact">District Support Desks</a></li>
                    </ul>
                </div>

                <div class="dir-col">
                    <h3>Crop Solutions</h3>
                    <ul>
                        <li>Paddy &amp; Irrigated Grains</li>
                        <li>Up-Country &amp; Low-Country Vegetables</li>
                        <li>Fruits &amp; Export Crops</li>
                        <li>Plantation &amp; Spice Crops</li>
                        <li>Protected &amp; Nursery Cultivation</li>
                    </ul>
                </div>

                <div class="dir-col">
                    <h3>Products &amp; Inputs</h3>
                    <ul>
                        <li>Certified Seeds &amp; Planting Material</li>
                        <li>Crop Nutrition &amp; Fertilizers</li>
                        <li>Integrated Crop Protection</li>
                        <li>Soil Health &amp; Compost Blends</li>
                        <li>Irrigation &amp; Farm Equipment</li>
                    </ul>
                </div>

                <div class="dir-col">
                    <h3>Public &amp; Portal Services</h3>
                    <ul>
                        <li><a href="Marketplace.aspx">Marketplace</a></li>
                        <li><a href="Marketplace.aspx#feedback">Feedback</a></li>
                    </ul>
                </div>
            </div>
        </section>

        <!-- About Us Section -->
        <section id="about" class="section">
            <div class="section-header">
                <span class="section-tag">About Us</span>
                <h2>Built for Transparent &amp; Reliable Agricultural Supply Chains</h2>
                <p>
                    AgriConnect empowers growers and agricultural businesses across Sri Lanka by simplifying how
                    farming inputs are requested, quoted, verified, and delivered.
                </p>
            </div>

            <div class="cards-3">
                <div class="card">
                    <h3>Our Mission</h3>
                    <p>
                        To reduce input sourcing delays and price uncertainty for farmers by connecting them directly
                        with verified suppliers under agricultural officer oversight.
                    </p>
                </div>
                <div class="card">
                    <h3>How We Work</h3>
                    <p>
                        Farmers post supply requirements, suppliers submit competitive quotations, officers review
                        and approve quality offers, and farmers confirm orders seamlessly.
                    </p>
                </div>
                <div class="card">
                    <h3>Community &amp; Support</h3>
                    <p>
                        Explore our marketplace items, share or read feedback, check platform FAQs, and contact our
                        support desk for assistance across Sri Lanka.
                    </p>
                </div>
            </div>
        </section>
       

        <!-- FAQ & Answers Section -->
        <section id="faq" class="section">
            <div class="section-header">
                <span class="section-tag">FAQ &amp; Answers</span>
                <h2>Frequently Asked Questions</h2>
                <p>Clear answers to common questions from farmers, suppliers, and visitors.</p>
            </div>

            <div class="faq-list">
                <details class="faq-item" open>
                    <summary>1. How can I view available agricultural inputs on AgriConnect?</summary>
                    <div class="faq-answer">
                        Click <strong>Marketplace</strong> in the navigation bar or quick directory to browse and search
                        available agricultural inputs and listings.
                    </div>
                </details>

                <details class="faq-item">
                    <summary>2. How does the quotation and order confirmation process work?</summary>
                    <div class="faq-answer">
                        Once a farmer submits a supply request, suppliers submit quotations with unit prices, stock
                        quantities, and delivery estimates. An agricultural officer reviews and approves valid offers,
                        after which the farmer confirms the preferred quotation to finalize the order.
                    </div>
                </details>

                <details class="faq-item">
                    <summary>3. How are supplier companies and user accounts verified?</summary>
                    <div class="faq-answer">
                        Registered farmers, suppliers, and officers are maintained with active account statuses.
                        Administrators monitor system logs and manage account status (Active, Suspended, or Inactive)
                        to ensure trustworthy participation.
                    </div>
                </details>

                <details class="faq-item">
                    <summary>4. Where can I read or submit feedback?</summary>
                    <div class="faq-answer">
                        Click <strong>Feedback</strong> to go directly to the feedback section on the Marketplace page.
                    </div>
                </details>

                <details class="faq-item">
                    <summary>5. How can I contact AgriConnect for onboarding or technical assistance?</summary>
                    <div class="faq-answer">
                        You can reach our support team directly by phone (+94 11 234 5678) or email
                        (agriconnect@gmail.com) using the Contact Us details below.
                    </div>
                </details>
            </div>
        </section>

        <!-- Contact Information -->
        <section id="contact" class="section">
            <div class="section-header">
                <span class="section-tag">Contact Us</span>
                <h2>Contact Information &amp; Support Desk</h2>
                <p>Reach out to our team in Sri Lanka for registration help, supply queries, or general support.</p>
            </div>

            <div class="card">
                <h3>Contact Details</h3>
                <div class="contact-item">
                    <strong>Location:</strong><br />
                    AgriConnect Support Hub, Colombo, Sri Lanka
                </div>
                <div class="contact-item">
                    <strong>Phone:</strong><br />
                    +94 11 234 5678 / +94 77 123 4567
                </div>
                <div class="contact-item">
                    <strong>Email:</strong><br />
                    agriconnect@gmail.com
                </div>
                <div class="contact-item">
                    <strong>Support Hours:</strong><br />
                    Monday – Saturday, 8:30 AM – 5:30 PM
                </div>
            </div>
        </section>

        <!-- Footer -->
        <footer class="footer">
            <div class="footer-inner">
                <div><strong>AgriConnect</strong> &copy; 2026. All Rights Reserved.</div>
                <div class="footer-links">
                    <a href="#about">About Us</a>
                    <a href="#solutions">Solutions</a>
                    <a href="Marketplace.aspx">Marketplace</a>
                    <a href="Marketplace.aspx#feedback">Feedback</a>
                    <a href="#faq">FAQ</a>
                    <a href="#contact">Contact</a>
                </div>
            </div>
        </footer>
    </form>
</body>
</html>