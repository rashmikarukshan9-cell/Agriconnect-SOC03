<%@ Page Language="C#" AutoEventWireup="true" Async="true" CodeBehind="Marketplace.aspx.cs" Inherits="AgriConnect.WebForms.Marketplace" %>
<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>AgriConnect | Marketplace &amp; Feedback</title>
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
            --error-red: #b43229;
        }

        * {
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
            gap: 18px;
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

        /* Page Header Banner */
        .page-banner {
            background: linear-gradient(120deg, var(--forest-dark), var(--forest-mid));
            color: #ffffff;
            padding: 46px 24px;
        }

        .page-banner-inner {
            max-width: 1240px;
            margin: 0 auto;
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 20px;
        }

        .page-banner h1 {
            font-size: 2rem;
            margin-bottom: 6px;
        }

        .page-banner p {
            color: #e4efe2;
            max-width: 680px;
            font-size: 0.98rem;
        }

        .banner-links {
            display: flex;
            gap: 12px;
            flex-wrap: wrap;
        }

        .btn-gold {
            background-color: var(--earth-gold);
            color: #182319;
            text-decoration: none;
            padding: 10px 18px;
            border-radius: 6px;
            font-weight: 700;
            font-size: 0.92rem;
        }

        .btn-light-outline {
            border: 1px solid rgba(255, 255, 255, 0.65);
            color: #ffffff;
            text-decoration: none;
            padding: 10px 18px;
            border-radius: 6px;
            font-weight: 600;
            font-size: 0.92rem;
        }

        /* Sections */
        .section {
            max-width: 1240px;
            margin: 0 auto;
            padding: 52px 24px;
        }

        .section-header {
            margin-bottom: 24px;
        }

        .section-tag {
            color: var(--leaf-accent);
            font-weight: 700;
            font-size: 0.82rem;
            text-transform: uppercase;
            letter-spacing: 1.3px;
        }

        .section-header h2 {
            font-size: 1.75rem;
            color: var(--forest-dark);
            margin-top: 4px;
        }

        .section-header p {
            color: var(--text-muted);
            margin-top: 4px;
        }

        /* Search Bar */
        .search-box {
            background: var(--card-bg);
            border: 1px solid var(--border-soft);
            border-radius: 10px;
            padding: 18px;
            margin-bottom: 24px;
            display: flex;
            gap: 12px;
            flex-wrap: wrap;
            align-items: center;
            box-shadow: 0 3px 12px rgba(27, 54, 32, 0.04);
        }

        .search-input {
            flex: 1;
            min-width: 240px;
            padding: 11px 14px;
            border: 1px solid #c3cfc0;
            border-radius: 6px;
            font-size: 0.95rem;
        }

        .btn-action {
            background-color: var(--forest-mid);
            color: #ffffff;
            border: none;
            padding: 11px 20px;
            border-radius: 6px;
            font-weight: 600;
            font-size: 0.94rem;
            cursor: pointer;
        }

        .btn-action:hover {
            background-color: var(--forest-dark);
        }

        .btn-clear {
            background-color: #eef2ec;
            color: var(--text-dark);
            border: 1px solid #c9d3c5;
            padding: 11px 16px;
            border-radius: 6px;
            font-weight: 600;
            font-size: 0.94rem;
            cursor: pointer;
        }

        /* Crop Cards Grid */
        .cards-grid {
            display: grid;
            grid-template-columns: repeat(3, 1fr);
            gap: 22px;
        }

        .crop-card {
            background: var(--card-bg);
            border: 1px solid var(--border-soft);
            border-radius: 10px;
            padding: 22px;
            box-shadow: 0 3px 12px rgba(27, 54, 32, 0.04);
            display: flex;
            flex-direction: column;
            justify-content: space-between;
        }

        .crop-img {
            width: 100%;
            height: 165px;
            object-fit: cover;
            border-radius: 8px;
            margin-bottom: 12px;
            border: 1px solid var(--border-soft);
        }

        .badge-available {
            display: inline-block;
            background-color: #e6f3e3;
            color: var(--forest-mid);
            font-size: 0.76rem;
            font-weight: 700;
            padding: 3px 10px;
            border-radius: 12px;
            margin-bottom: 10px;
            width: fit-content;
        }

        .crop-title {
            font-size: 1.2rem;
            color: var(--forest-dark);
            margin-bottom: 6px;
        }

        .price-tag {
            font-size: 1.15rem;
            font-weight: 700;
            color: var(--leaf-accent);
            margin-bottom: 12px;
        }

        .meta-list {
            list-style: none;
            font-size: 0.9rem;
            color: var(--text-muted);
            border-top: 1px solid #eef2ec;
            padding-top: 12px;
        }

        .meta-list li {
            margin-bottom: 6px;
        }

        .meta-list strong {
            color: var(--text-dark);
        }

        /* Feedback Layout */
        .feedback-grid {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 24px;
            align-items: start;
        }

        .form-row-2 {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 12px;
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
            margin-bottom: 14px;
        }

        .form-group {
            margin-bottom: 14px;
        }

        .form-group label {
            display: block;
            font-size: 0.88rem;
            font-weight: 600;
            margin-bottom: 5px;
            color: var(--forest-dark);
        }

        .form-control {
            width: 100%;
            padding: 10px 12px;
            border: 1px solid #c3cfc0;
            border-radius: 6px;
            font-size: 0.93rem;
            font-family: inherit;
            background-color: #ffffff;
        }

        .feedback-stack {
            display: flex;
            flex-direction: column;
            gap: 14px;
        }

        .feedback-item {
            background: var(--card-bg);
            border: 1px solid var(--border-soft);
            border-radius: 10px;
            padding: 18px 20px;
            box-shadow: 0 2px 8px rgba(27, 54, 32, 0.03);
        }

        .feedback-top {
            display: flex;
            justify-content: space-between;
            align-items: center;
            gap: 10px;
            flex-wrap: wrap;
            margin-bottom: 8px;
        }

        .feedback-user {
            font-weight: 700;
            color: var(--forest-dark);
        }

        .feedback-role {
            background-color: #eef5ec;
            color: var(--forest-mid);
            font-size: 0.78rem;
            font-weight: 600;
            padding: 2px 9px;
            border-radius: 10px;
            margin-left: 6px;
        }

        .feedback-rating {
            font-weight: 700;
            color: #b77e1d;
            font-size: 0.9rem;
        }

        .feedback-comment {
            color: var(--text-muted);
            font-size: 0.94rem;
            margin-bottom: 6px;
        }

        .feedback-date {
            font-size: 0.8rem;
            color: #718075;
        }

        .msg-success {
            display: block;
            margin-top: 10px;
            color: var(--forest-mid);
            font-weight: 600;
            font-size: 0.9rem;
        }

        .msg-error {
            display: block;
            margin-top: 10px;
            color: var(--error-red);
            font-weight: 600;
            font-size: 0.9rem;
        }

        /* Footer */
        .footer {
            background-color: var(--forest-dark);
            color: #d9e7d6;
            padding: 32px 24px;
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

        @media (max-width: 960px) {
            .cards-grid, .feedback-grid, .form-row-2 {
                grid-template-columns: 1fr;
            }
        }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <!-- Top Navigation -->
        <header class="topbar">
            <div class="topbar-inner">
                <a href="Default.aspx" class="brand">
                    <span class="brand-title">AgriConnect</span>
                    <span class="brand-sub">Agricultural Supply &amp; Advisory Network</span>
                </a>
                <nav class="nav-links">
                    <a href="Default.aspx#about">About Us</a>
                    <a href="Default.aspx#solutions">Solutions</a>
                    <a href="Default.aspx#faq">FAQ</a>
                    <a href="Default.aspx#contact">Contact</a>
                    <a href="Marketplace.aspx">Marketplace</a>
                    <a href="#feedback">Feedback</a>
                    <a href="Register.aspx" class="btn-register">Register</a>
                    <a href="Login.aspx" class="btn-login">Login</a>
                </nav>
            </div>
        </header>

        <!-- Banner -->
        <div class="page-banner">
            <div class="page-banner-inner">
                <div>
                    <h1>Agricultural Marketplace &amp; Feedback</h1>
                    <p>Browse available crop listings from farmers, search by crop or farmer, and share community feedback.</p>
                </div>
                <div class="banner-links">
                    <a href="Default.aspx" class="btn-light-outline">Back to Home</a>
                    <a href="#feedback" class="btn-gold">Jump to Feedback</a>
                </div>
            </div>
        </div>

        <!-- Marketplace Section -->
        <section class="section">
            <div class="section-header">
                <span class="section-tag">Marketplace</span>
                <h2>Available Crop Listings</h2>
                <p>Search by crop name, farmer name, or crop ID.</p>
            </div>

            <div class="search-box">
                <asp:TextBox ID="txtSearch" runat="server" CssClass="search-input" placeholder="Search crop (e.g., Paddy, Tomato, Seed) or farmer name..."></asp:TextBox>
                <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn-action" OnClick="btnSearch_Click" />
                <asp:Button ID="btnReset" runat="server" Text="Show All" CssClass="btn-clear" OnClick="btnReset_Click" />
            </div>

            <asp:Label ID="lblMarketplaceMessage" runat="server" CssClass="msg-error"></asp:Label>

            <div class="cards-grid">
                <asp:Repeater ID="rptListings" runat="server">
                    <ItemTemplate>
                        <div class="crop-card">
                            <div>
                                <img src='<%# GetCropImageUrl(Eval("PhotoPath")) %>' alt='<%# Eval("CropName") %>' class="crop-img" />
                                <span class="badge-available">Available</span>
                                <h3 class="crop-title"><%# Eval("CropName") %></h3>
                                <div class="price-tag">
                                    LKR <%# Eval("PricePerUnit", "{0:N2}") %> / <%# string.IsNullOrEmpty(Eval("Unit")?.ToString()) ? "Kg" : Eval("Unit") %>
                                </div>
                            </div>
                            <ul class="meta-list">
                                <li><strong>Available Qty:</strong> <%# Eval("Quantity") %> <%# string.IsNullOrEmpty(Eval("Unit")?.ToString()) ? "Kg" : Eval("Unit") %></li>
                                <li><strong>Farmer:</strong> <%# Eval("FarmerName") %> (<%# Eval("FarmerID") %>)</li>
                                <li><strong>Contact:</strong> <%# Eval("ContactNumber") %></li>
                                <li><strong>Listing ID:</strong> <%# Eval("CropID") %></li>
                            </ul>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>
            </div>
        </section>

        <!-- Feedback & Complaint Section -->
        <section id="feedback" class="section">
            <div class="section-header">
                <span class="section-tag">Feedback</span>
                <h2>Community Feedback &amp; Reviews</h2>
                <p>Read feedback from platform users or submit your own rating and comment.</p>
            </div>

            <!-- Side-by-Side Forms: Submit Feedback (Left) & Complaint to Officer (Right) -->
            <div class="feedback-grid">
                <!-- Submit Feedback Form -->
                <div class="card">
                    <h3>Submit Feedback</h3>
                    <div class="form-group">
                        <label for="txtFbName">Your Name</label>
                        <asp:TextBox ID="txtFbName" runat="server" CssClass="form-control" placeholder="Enter your name"></asp:TextBox>
                    </div>
                    <div class="form-group">
                        <label for="ddlFbRole">Role</label>
                        <asp:DropDownList ID="ddlFbRole" runat="server" CssClass="form-control">
                            <asp:ListItem Text="Farmer" Value="Farmer"></asp:ListItem>
                            <asp:ListItem Text="Supplier" Value="Supplier"></asp:ListItem>
                            <asp:ListItem Text="Officer" Value="Officer"></asp:ListItem>
                            <asp:ListItem Text="Visitor" Value="Visitor"></asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="form-group">
                        <label for="ddlRating">Rating (1 - 5)</label>
                        <asp:DropDownList ID="ddlRating" runat="server" CssClass="form-control">
                            <asp:ListItem Text="5 - Excellent" Value="5"></asp:ListItem>
                            <asp:ListItem Text="4 - Good" Value="4"></asp:ListItem>
                            <asp:ListItem Text="3 - Average" Value="3"></asp:ListItem>
                            <asp:ListItem Text="2 - Below Average" Value="2"></asp:ListItem>
                            <asp:ListItem Text="1 - Poor" Value="1"></asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="form-group">
                        <label for="txtComment">Comment</label>
                        <asp:TextBox ID="txtComment" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3" placeholder="Share your experience with AgriConnect..."></asp:TextBox>
                    </div>
                    <asp:Button ID="btnSubmitFeedback" runat="server" Text="Post Feedback" CssClass="btn-action" OnClick="btnSubmitFeedback_Click" />
                    <asp:Label ID="lblFeedbackStatus" runat="server"></asp:Label>
                </div>

                <!-- Complaint Card (Sent to Officer Only; Hidden from Marketplace Feed) -->
                <div id="complaint" class="card">
                    <span class="section-tag">Officer Escalation</span>
                    <h3 style="margin-top: 4px; margin-bottom: 4px;">Report an Issue / Complaint to Officer</h3>
                    <p style="font-size: 0.9rem; color: var(--text-muted); margin-bottom: 16px;">
                        Complaints are routed directly to the Agricultural Officer and are not listed in public community feedback.
                    </p>

                    <div class="form-row-2">
                        <div class="form-group" style="margin-bottom: 12px;">
                            <label for="txtComplaintName">Your Name</label>
                            <asp:TextBox ID="txtComplaintName" runat="server" CssClass="form-control" placeholder="Enter your name"></asp:TextBox>
                        </div>
                        <div class="form-group" style="margin-bottom: 12px;">
                            <label for="txtComplaintEmail">Your Email</label>
                            <asp:TextBox ID="txtComplaintEmail" runat="server" CssClass="form-control" placeholder="Enter your email"></asp:TextBox>
                        </div>
                    </div>

                    <div class="form-row-2">
                        <div class="form-group" style="margin-bottom: 12px;">
                            <label for="ddlComplaintRole">Role</label>
                            <asp:DropDownList ID="ddlComplaintRole" runat="server" CssClass="form-control">
                                <asp:ListItem Text="Visitor" Value="Visitor"></asp:ListItem>
                                <asp:ListItem Text="Supplier" Value="Supplier"></asp:ListItem>
                                <asp:ListItem Text="Farmer" Value="Farmer"></asp:ListItem>
                                <asp:ListItem Text="Officer" Value="Officer"></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="form-group" style="margin-bottom: 12px;">
                            <label for="ddlComplaintRating">Rating (1 - 5)</label>
                            <asp:DropDownList ID="ddlComplaintRating" runat="server" CssClass="form-control">
                                <asp:ListItem Text="1 - Poor" Value="1"></asp:ListItem>
                                <asp:ListItem Text="2 - Below Average" Value="2"></asp:ListItem>
                                <asp:ListItem Text="3 - Average" Value="3"></asp:ListItem>
                                <asp:ListItem Text="4 - Good" Value="4"></asp:ListItem>
                                <asp:ListItem Text="5 - Excellent" Value="5"></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>

                    <div class="form-group" style="margin-bottom: 14px;">
                        <label for="txtComplaintText">Complaint Details</label>
                        <asp:TextBox ID="txtComplaintText" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" placeholder="Describe your complaint..."></asp:TextBox>
                    </div>

                    <asp:Button ID="btnSendComplaint" runat="server" Text="Send Complaint to Officer" CssClass="btn-action" OnClick="btnSendComplaint_Click" />
                    <asp:Label ID="lblComplaintStatus" runat="server"></asp:Label>
                </div>
            </div>

            <!-- Feedback List Displayed Below Both Forms -->
            <div style="margin-top: 28px;">
                <asp:Label ID="lblFeedbackListError" runat="server" CssClass="msg-error"></asp:Label>
                <div class="feedback-stack">
                    <asp:Repeater ID="rptFeedbacks" runat="server">
                        <ItemTemplate>
                            <div class="feedback-item">
                                <div class="feedback-top">
                                    <div>
                                        <span class="feedback-user"><%# Eval("UserName") %></span>
                                        <span class="feedback-role"><%# Eval("UserRole") %></span>
                                    </div>
                                    <span class="feedback-rating">★ <%# Eval("Rating") %> / 5</span>
                                </div>
                                <p class="feedback-comment"><%# Eval("Comment") %></p>
                                <div class="feedback-date"><%# Eval("SubmittedAt") %></div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                </div>
            </div>

            <div style="margin-top: 18px; padding-top: 12px; border-top: 1px solid var(--border-soft); font-size: 0.86rem; color: var(--text-muted);">
                <asp:Label ID="lblAsmxFeedbackList" runat="server" Text=""></asp:Label>
            </div>
        </section>

        <!-- Footer -->
        <footer class="footer">
            <div class="footer-inner">
                <div><strong>AgriConnect</strong> &copy; 2026. All Rights Reserved.</div>
                <div class="footer-links">
                    <a href="Default.aspx#about">About Us</a>
                    <a href="Default.aspx#solutions">Solutions</a>
                    <a href="Marketplace.aspx">Marketplace</a>
                    <a href="#feedback">Feedback</a>
                    <a href="Default.aspx#faq">FAQ</a>
                    <a href="Default.aspx#contact">Contact</a>
                </div>
            </div>
        </footer>
    </form>
</body>
</html>