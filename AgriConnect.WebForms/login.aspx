<%@ Page Language="C#" AutoEventWireup="true" Async="true" CodeBehind="Login.aspx.cs" Inherits="AgriConnect.WebForms.Login" %>
<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>AgriConnect | Login</title>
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

        body {
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            background-color: var(--cream-bg);
            color: var(--text-dark);
            line-height: 1.6;
            min-height: 100vh;
            display: flex;
            flex-direction: column;
        }

        .topbar {
            background-color: var(--forest-dark);
            color: #ffffff;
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
            font-size: 1.35rem;
            font-weight: 700;
        }

        .brand-sub {
            font-size: 0.7rem;
            text-transform: uppercase;
            letter-spacing: 1.6px;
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
            font-size: 0.92rem;
            font-weight: 500;
        }

        .nav-links a:hover {
            color: #f4c86a;
        }

        .btn-reg-nav {
            background-color: rgba(255, 255, 255, 0.12);
            border: 1px solid rgba(255, 255, 255, 0.3);
            padding: 7px 14px;
            border-radius: 6px;
        }

        .main-wrap {
            flex: 1;
            display: flex;
            align-items: center;
            justify-content: center;
            padding: 40px 20px;
        }

        .auth-card {
            width: 100%;
            max-width: 440px;
            background: var(--card-bg);
            border: 1px solid var(--border-soft);
            border-radius: 12px;
            padding: 32px;
            box-shadow: 0 6px 24px rgba(27, 54, 32, 0.08);
        }

        .auth-header {
            margin-bottom: 22px;
        }

        .auth-tag {
            color: var(--leaf-accent);
            font-size: 0.8rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 1.2px;
        }

        .auth-header h1 {
            font-size: 1.7rem;
            color: var(--forest-dark);
            margin-top: 4px;
        }

        .auth-header p {
            color: var(--text-muted);
            font-size: 0.92rem;
            margin-top: 4px;
        }

        .form-group {
            margin-bottom: 15px;
        }

        .form-group label {
            display: block;
            font-size: 0.88rem;
            font-weight: 600;
            color: var(--forest-dark);
            margin-bottom: 5px;
        }

        .form-control {
            width: 100%;
            padding: 10px 12px;
            border: 1px solid #c3cfc0;
            border-radius: 6px;
            font-size: 0.94rem;
            font-family: inherit;
            background-color: #ffffff;
        }

        .form-control:focus {
            outline: none;
            border-color: var(--leaf-accent);
        }

        .btn-submit {
            width: 100%;
            background-color: var(--forest-mid);
            color: #ffffff;
            border: none;
            padding: 12px;
            border-radius: 6px;
            font-size: 0.98rem;
            font-weight: 600;
            cursor: pointer;
            margin-top: 4px;
        }

        .btn-submit:hover {
            background-color: var(--forest-dark);
        }

        .msg-error {
            display: block;
            margin-top: 12px;
            color: var(--error-red);
            font-weight: 600;
            font-size: 0.9rem;
        }

        .auth-footer {
            margin-top: 18px;
            padding-top: 16px;
            border-top: 1px solid #eef2ec;
            text-align: center;
            font-size: 0.9rem;
            color: var(--text-muted);
        }

        .auth-footer a {
            color: var(--forest-mid);
            font-weight: 600;
            text-decoration: none;
        }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <header class="topbar">
            <div class="topbar-inner">
                <a href="Default.aspx" class="brand">
                    <span class="brand-title">AgriConnect</span>
                    <span class="brand-sub">Agricultural Supply &amp; Advisory Network</span>
                </a>
                <nav class="nav-links">
                    <a href="Default.aspx">Home</a>
                    <a href="Marketplace.aspx">Marketplace</a>
                    <a href="Register.aspx" class="btn-reg-nav">Register</a>
                </nav>
            </div>
        </header>

        <main class="main-wrap">
            <div class="auth-card">
                <div class="auth-header">
                    <span class="auth-tag">User Sign In</span>
                    <h1>Welcome Back</h1>
                    <p>Sign in as a Farmer, Supplier, or Officer.</p>
                </div>

                <div class="form-group">
                    <label for="ddlRole">Role</label>
                    <asp:DropDownList ID="ddlRole" runat="server" CssClass="form-control" ClientIDMode="Static">
                        <asp:ListItem Text="Farmer" Value="Farmer"></asp:ListItem>
                        <asp:ListItem Text="Supplier" Value="Supplier"></asp:ListItem>
                        <asp:ListItem Text="Officer" Value="Officer"></asp:ListItem>
                    </asp:DropDownList>
                </div>

                <div class="form-group">
                    <label for="txtEmail">Email Address</label>
                    <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" ClientIDMode="Static" TextMode="Email" placeholder="name@example.com"></asp:TextBox>
                </div>

                <div class="form-group">
                    <label for="txtPassword">Password</label>
                    <asp:TextBox ID="txtPassword" runat="server" CssClass="form-control" ClientIDMode="Static" TextMode="Password" placeholder="Enter password"></asp:TextBox>
                </div>

                <asp:Button ID="btnLogin" runat="server" Text="Login" CssClass="btn-submit" OnClick="btnLogin_Click" />
                <asp:Label ID="lblMessage" runat="server" CssClass="msg-error" ClientIDMode="Static"></asp:Label>

                <div class="auth-footer">
                    New Farmer or Supplier? <a href="Register.aspx">Create an account</a>
                </div>
            </div>
        </main>
    </form>
</body>
</html>