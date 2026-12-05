<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="FarmerDashboard.aspx.cs" Inherits="AgriConnect.WebForms.FarmerDashboard" Async="true" %>
<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Farmer Dashboard | AgriConnect</title>
    <style>
        :root {
            --forest-dark: #152e19;
            --forest-mid: #26522c;
            --leaf-accent: #3d8230;
            --leaf-light: #eaf4e7;
            --gold-accent: #d49b35;
            --gold-hover: #be8623;
            --bg-cream: #f4f7f1;
            --card-white: #ffffff;
            --text-main: #1b261c;
            --text-sub: #566658;
            --border-color: #dce5d8;
            --danger-red: #b8352b;
            --info-blue: #1e5b8a;
        }

- { box-sizing: border-box; margin: 0; padding: 0; }

        body {
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            background-color: var(--bg-cream);
            color: var(--text-main);
            line-height: 1.55;
        }

        /* Header */
        .topbar {
            background-color: var(--forest-dark);
            color: #ffffff;
            padding: 14px 28px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 14px;
            box-shadow: 0 3px 12px rgba(0, 0, 0, 0.16);
            position: sticky;
            top: 0;
            z-index: 20;
        }
        .brand-title { font-size: 1.32rem; font-weight: 700; display: block; }
        .brand-sub { font-size: 0.7rem; text-transform: uppercase; letter-spacing: 1.5px; color: #bfe0ba; }

        .nav-actions { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }
        .nav-link {
            color: #eef6ec;
            text-decoration: none;
            font-size: 0.88rem;
            font-weight: 600;
            padding: 7px 14px;
            border-radius: 7px;
            border: 1px solid rgba(255, 255, 255, 0.24);
            background: transparent;
            cursor: pointer;
            transition: background-color 0.2s ease;
        }
        .nav-link:hover { background-color: rgba(255, 255, 255, 0.14); }

        /* Hero Banner */
        .hero {
            background: linear-gradient(105deg, rgba(21, 46, 25, 0.96) 0%, rgba(38, 82, 44, 0.90) 60%, rgba(29, 66, 35, 0.88) 100%);
            color: #ffffff;
            padding: 30px 28px;
            border-bottom: 4px solid var(--gold-accent);
        }
        .hero-inner {
            max-width: 1260px;
            margin: 0 auto;
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 18px;
        }
        .hero-pill {
            display: inline-block;
            background: rgba(212, 155, 53, 0.2);
            border: 1px solid rgba(247, 207, 123, 0.55);
            color: #ffe19c;
            font-size: 0.72rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 1px;
            padding: 4px 10px;
            border-radius: 999px;
            margin-bottom: 8px;
        }
        .hero h1 { font-size: 1.75rem; font-weight: 700; margin-bottom: 4px; }
        .hero p { color: #e4f1e2; font-size: 0.94rem; }

        .btn-gold {
            background-color: var(--gold-accent);
            color: #162117;
            border: none;
            padding: 10px 18px;
            border-radius: 7px;
            font-weight: 700;
            font-size: 0.9rem;
            cursor: pointer;
            transition: background-color 0.2s ease, transform 0.15s ease;
        }
        .btn-gold:hover { background-color: var(--gold-hover); transform: translateY(-1px); }

        /* Layout */
        .container { max-width: 1260px; margin: 26px auto 44px; padding: 0 24px; }

        .kpi-grid {
            display: grid;
            grid-template-columns: repeat(3, 1fr);
            gap: 18px;
            margin-bottom: 22px;
        }
        .kpi-card {
            background: var(--card-white);
            border: 1px solid var(--border-color);
            border-left: 5px solid var(--leaf-accent);
            border-radius: 10px;
            padding: 18px 20px;
            box-shadow: 0 4px 14px rgba(21, 46, 25, 0.05);
        }
        .kpi-card.gold { border-left-color: var(--gold-accent); }
        .kpi-card.blue { border-left-color: var(--info-blue); }
        .kpi-label { font-size: 0.78rem; font-weight: 700; text-transform: uppercase; letter-spacing: 0.8px; color: var(--text-sub); }
        .kpi-value { font-size: 1.55rem; font-weight: 800; color: var(--forest-dark); margin-top: 4px; }
        .kpi-note { font-size: 0.82rem; color: var(--text-sub); margin-top: 2px; }

        .status-msg {
            display: block;
            margin-bottom: 20px;
            padding: 12px 16px;
            border-radius: 8px;
            font-size: 0.92rem;
            font-weight: 600;
        }

        .panel {
            background: var(--card-white);
            border: 1px solid var(--border-color);
            border-radius: 12px;
            padding: 22px;
            box-shadow: 0 5px 18px rgba(21, 46, 25, 0.05);
            margin-bottom: 24px;
        }

        .panel-header {
            border-bottom: 2px solid var(--border-color);
            padding-bottom: 12px;
            margin-bottom: 18px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 10px;
        }
        .panel-tag {
            font-size: 0.72rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 1px;
            color: var(--leaf-accent);
            display: block;
        }
        .panel-header h2 { font-size: 1.18rem; color: var(--forest-dark); margin-top: 2px; }
        .readonly-badge {
            background-color: #e6f0f8;
            color: var(--info-blue);
            border: 1px solid #b9d4ea;
            font-size: 0.75rem;
            font-weight: 700;
            padding: 4px 10px;
            border-radius: 999px;
            text-transform: uppercase;
            letter-spacing: 0.6px;
        }

        /* GridView */
        .grid-wrap { overflow-x: auto; }
        .gridview { width: 100%; border-collapse: collapse; font-size: 0.9rem; }
        .gridview th {
            background-color: var(--forest-dark);
            color: #ffffff;
            text-align: left;
            padding: 11px 12px;
            font-weight: 600;
            white-space: nowrap;
        }
        .gridview td {
            padding: 11px 12px;
            border-bottom: 1px solid var(--border-color);
            color: var(--text-main);
            vertical-align: middle;
        }
        .gridview tr:nth-child(even) td { background-color: #f9fbf8; }
        .gridview tr:hover td { background-color: var(--leaf-light); }

        .action-btn {
            padding: 6px 13px;
            border-radius: 6px;
            border: none;
            font-size: 0.82rem;
            font-weight: 600;
            cursor: pointer;
            margin-right: 6px;
        }
        .btn-confirm { background-color: var(--leaf-accent); color: #ffffff; }
        .btn-confirm:hover { background-color: #306925; }
        .btn-decline { background-color: var(--danger-red); color: #ffffff; }
        .btn-decline:hover { background-color: #932820; }
        .action-btn:disabled { opacity: 0.42; cursor: not-allowed; }
        .action-btn {
            padding: 6px 13px;
            border-radius: 6px;
            border: none;
            font-size: 0.82rem;
            font-weight: 600;
            cursor: pointer;
            margin-right: 6px;
        }
        .btn-confirm { background-color: var(--leaf-accent); color: #ffffff; }
        .btn-confirm:hover { background-color: #306925; }
        .btn-decline { background-color: var(--danger-red); color: #ffffff; }
        .btn-decline:hover { background-color: #932820; }
        .action-btn:disabled { opacity: 0.42; cursor: not-allowed; }

        /* Delivery Status Badges */
        .del-badge {
            display: inline-block;
            padding: 4px 10px;
            border-radius: 999px;
            font-size: 0.78rem;
            font-weight: 700;
            white-space: nowrap;
        }
        .del-confirmed { background-color: #e6f0f8; color: #1e5b8a; border: 1px solid #b9d4ea; }
        .del-dispatched { background-color: #fff4dc; color: #9a6509; border: 1px solid #f0cf8b; }
        .del-delivered { background-color: #e4f5e2; color: #246822; border: 1px solid #b5dfb2; }
        .del-pending { background-color: #eef2ed; color: #566658; border: 1px solid #d5dfd2; }

        /* Forms */
        .two-col {
            display: grid;
            grid-template-columns: repeat(2, 1fr);
            gap: 22px;
            margin-bottom: 24px;
        }
        .form-grid {
            display: grid;
            grid-template-columns: repeat(2, 1fr);
            gap: 14px;
        }
        .form-group { display: flex; flex-direction: column; }
        .form-group.full { grid-column: 1 / -1; }
        .form-group label {
            font-size: 0.84rem;
            font-weight: 600;
            color: var(--forest-dark);
            margin-bottom: 5px;
        }
        .form-control {
            padding: 9px 12px;
            border: 1px solid #c4d0c1;
            border-radius: 7px;
            font-size: 0.9rem;
            font-family: inherit;
            background-color: #ffffff;
        }
        .form-control:focus {
            outline: none;
            border-color: var(--leaf-accent);
            box-shadow: 0 0 0 3px rgba(61, 130, 48, 0.14);
        }

        .btn-primary {
            background-color: var(--forest-mid);
            color: #ffffff;
            border: none;
            padding: 10px 18px;
            border-radius: 7px;
            font-size: 0.9rem;
            font-weight: 600;
            cursor: pointer;
            margin-top: 14px;
            transition: background-color 0.2s ease;
        }
        .btn-primary:hover { background-color: var(--forest-dark); }

        /* Marketplace Cards */
        .crop-grid {
            display: grid;
            grid-template-columns: repeat(auto-fill, minmax(230px, 1fr));
            gap: 16px;
        }
        .crop-card {
            border: 1px solid var(--border-color);
            border-radius: 10px;
            overflow: hidden;
            background: #ffffff;
            box-shadow: 0 3px 10px rgba(21, 46, 25, 0.04);
        }
        .crop-img {
            width: 100%;
            height: 132px;
            object-fit: cover;
            display: block;
            background-color: #e8f0e6;
        }
        .crop-body { padding: 12px 14px; }
        .crop-name { font-size: 1rem; font-weight: 700; color: var(--forest-dark); }
        .crop-meta { font-size: 0.82rem; color: var(--text-sub); margin-top: 4px; }
        .crop-price { font-size: 0.95rem; font-weight: 700; color: var(--leaf-accent); margin-top: 6px; }

        @media (max-width: 960px) {
            .kpi-grid, .two-col { grid-template-columns: 1fr; }
        }
        @media (max-width: 620px) {
            .form-grid { grid-template-columns: 1fr; }
        }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <header class="topbar">
            <div>
                <span class="brand-title">AgriConnect</span>
                <span class="brand-sub">Farmer Operations &amp; Quotation Portal</span>
            </div>
            <div class="nav-actions">
                <a href="Default.aspx" class="nav-link">Home</a>
                <a href="Marketplace.aspx" class="nav-link">Marketplace</a>
                <asp:LinkButton ID="btnLogout" runat="server" CssClass="nav-link" OnClick="btnLogout_Click">Logout</asp:LinkButton>
            </div>
        </header>

        <section class="hero">
            <div class="hero-inner">
                <div>
                    <span class="hero-pill">Farmer Workspace</span>
                    <h1>Welcome, <asp:Label ID="lblFarmerName" runat="server" Text="Farmer"></asp:Label></h1>
                    <p>
                        Farmer ID: <strong><asp:Label ID="lblFarmerId" runat="server" Text="-"></asp:Label></strong> —
                        Review officer-approved quotations, confirm or decline offers, submit supply requests, and list crops.
                    </p>
                </div>
                <div>
                    <asp:Button ID="btnRefreshAll" runat="server" Text="Refresh Dashboard" CssClass="btn-gold" OnClick="btnRefreshAll_Click" />
                </div>
            </div>
        </section>

        <main class="container">
            <section class="kpi-grid">
                <div class="kpi-card">
                    <div class="kpi-label">Quotations Listed</div>
                    <div class="kpi-value"><asp:Label ID="lblQuotationCount" runat="server" Text="0"></asp:Label></div>
                    <div class="kpi-note">Approved, confirmed &amp; declined quotations</div>
                </div>
                <div class="kpi-card gold">
                    <div class="kpi-label">Supply Request Status</div>
                    <div class="kpi-value"><asp:Label ID="lblRequestStatus" runat="server" Text="Ready"></asp:Label></div>
                    <div class="kpi-note">Submit new farm input requests below</div>
                </div>
                <div class="kpi-card blue">
                    <div class="kpi-label">Marketplace Crops</div>
                    <div class="kpi-value"><asp:Label ID="lblMarketplaceCount" runat="server" Text="0"></asp:Label></div>
                    <div class="kpi-note">Active available crop listings</div>
                </div>
            </section>

            <asp:Label ID="lblStatus" runat="server" CssClass="status-msg" Visible="false"></asp:Label>

            <!-- Quotations GridView -->
            <section class="panel">
                <div class="panel-header">
                    <div>
                        <span class="panel-tag">Quotation Verification &amp; Approval</span>
                        <h2>Officer Approved &amp; Farmer Quotations</h2>
                    </div>
                </div>

                <div class="grid-wrap">
                    <asp:GridView ID="gvQuotations" runat="server" AutoGenerateColumns="False" CssClass="gridview"
                        DataKeyNames="QuotationID" EmptyDataText="No officer-approved or farmer quotations found for your requests."
                        OnRowCommand="gvQuotations_RowCommand" OnRowDataBound="gvQuotations_RowDataBound">
                        <Columns>
                            <asp:BoundField DataField="QuotationID" HeaderText="Quotation ID" />
                            <asp:BoundField DataField="SupplierID" HeaderText="Supplier ID" />
                            <asp:BoundField DataField="RequestID" HeaderText="Request ID" />
                            <asp:BoundField DataField="ProposedPrice" HeaderText="Proposed Price" DataFormatString="{0:N2}" />
                            <asp:BoundField DataField="StockQuantity" HeaderText="Stock Qty" />
                            <asp:BoundField DataField="DeliveryEstimate" HeaderText="Delivery Estimate" />
                            
                            <asp:BoundField DataField="Status" HeaderText="Quotation Status" />
<asp:TemplateField HeaderText="Delivery Status">
    <ItemTemplate>
        <span class='<%# GetDeliveryBadgeClass(Eval("DeliveryStatus")) %>'>
            <%# string.IsNullOrWhiteSpace(Eval("DeliveryStatus")?.ToString()) ? "Pending Confirmation" : Eval("DeliveryStatus") %>
        </span>
    </ItemTemplate>
</asp:TemplateField>
                            <asp:TemplateField HeaderText="Farmer Action">
                                <ItemTemplate>
                                    <asp:Button ID="btnConfirm" runat="server" Text="Confirm"
                                        CommandName="ConfirmQuotation" CommandArgument='<%# Eval("QuotationID") %>'
                                        CssClass="action-btn btn-confirm" />
                                    <asp:Button ID="btnDecline" runat="server" Text="Decline"
                                        CommandName="DeclineQuotation" CommandArgument='<%# Eval("QuotationID") %>'
                                        CssClass="action-btn btn-decline" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </section>

            <!-- Supply Request & Crop Listing -->
            <div class="two-col">
                <section class="panel">
                    <div class="panel-header">
                        <div>
                            <span class="panel-tag">Farm Inputs</span>
                            <h2>Submit Supply Request</h2>
                        </div>
                    </div>

                    <div class="form-grid">
                        <div class="form-group">
                            <label for="txtItemName">Item Name *</label>
                            <asp:TextBox ID="txtItemName" runat="server" CssClass="form-control" placeholder="e.g., Urea Fertilizer"></asp:TextBox>
                        </div>
                        <div class="form-group">
                            <label for="txtRequestedQty">Requested Quantity</label>
                            <div style="display: flex; gap: 8px;">
                                <asp:TextBox ID="txtRequestedQty" runat="server" CssClass="form-control" TextMode="Number" placeholder="e.g., 50" style="flex: 1;"></asp:TextBox>
                                <asp:DropDownList ID="ddlUnit" runat="server" CssClass="form-control" style="width: 120px;">
                                    <asp:ListItem Text="Packets" Value="Packets" />
                                    <asp:ListItem Text="Kg" Value="Kg" />
                                    <asp:ListItem Text="Liters" Value="Liters" />
                                    <asp:ListItem Text="Bags" Value="Bags" />
                                </asp:DropDownList>
                            </div>

                        
                        </div>
                        <div class="form-group">
                            <label for="txtSupplierId">Supplier ID (Optional)</label>
                            <asp:TextBox ID="txtSupplierId" runat="server" CssClass="form-control" placeholder="e.g., SUP-10A2B"></asp:TextBox>
                        </div>
                        <div class="form-group">
                            <label for="txtPreferredDate">Preferred Date</label>
                            <asp:TextBox ID="txtPreferredDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                        </div>
                        <div class="form-group full">
                            <label for="txtDeliveryLocation">Delivery Location</label>
                            <asp:TextBox ID="txtDeliveryLocation" runat="server" CssClass="form-control" placeholder="e.g., Anamaduwa"></asp:TextBox>
                        </div>
                    </div>

                    <asp:Button ID="btnSubmitRequest" runat="server" Text="Submit Supply Request" CssClass="btn-primary" OnClick="btnSubmitRequest_Click" />
                </section>

                <section class="panel">
                    <div class="panel-header">
                        <div>
                            <span class="panel-tag">Marketplace</span>
                            <h2>Add Crop Listing</h2>
                        </div>
                    </div>

                   <div class="form-grid">
                        <div class="form-group">
                            <label for="txtCropName">Crop Name *</label>
                            <asp:TextBox ID="txtCropName" runat="server" CssClass="form-control" placeholder="e.g., Samba Rice"></asp:TextBox>
                        </div>
                        <div class="form-group">
                            <label for="txtCropQty">Quantity &amp; Unit</label>
                            <div style="display: flex; gap: 8px;">
                                <asp:TextBox ID="txtCropQty" runat="server" CssClass="form-control" TextMode="Number" placeholder="e.g., 200" style="flex: 1;"></asp:TextBox>
                                <asp:DropDownList ID="ddlCropUnit" runat="server" CssClass="form-control" style="width: 120px;">
                                    <asp:ListItem Text="Kg" Value="Kg" />
                                    <asp:ListItem Text="Tons" Value="Tons" />
                                    <asp:ListItem Text="Bags" Value="Bags" />
                                    <asp:ListItem Text="Liters" Value="Liters" />
                                    <asp:ListItem Text="Packets" Value="Packets" />
                                </asp:DropDownList>
                            </div>
                        </div>
                        <div class="form-group">
                            <label for="txtPricePerUnit">Price Per Unit (LKR)</label>
                            <asp:TextBox ID="txtPricePerUnit" runat="server" CssClass="form-control" placeholder="e.g., 190.00"></asp:TextBox>
                        </div>
                        <div class="form-group">
                            <label for="fuCropPhoto">Crop Photo (JPG / PNG / WEBP)</label>
                            <asp:FileUpload ID="fuCropPhoto" runat="server" CssClass="form-control" accept=".jpg,.jpeg,.png,.webp" />
                        </div>
                    </div>

                    <asp:Button ID="btnAddCrop" runat="server" Text="Add Crop to Marketplace" CssClass="btn-primary" OnClick="btnAddCrop_Click" />
                </section>
            </div>

            <!-- Marketplace Listings Preview -->
            <section class="panel">
                <div class="panel-header">
                    <div>
                        <span class="panel-tag">Marketplace Preview</span>
                        <h2>Available Crops</h2>
                    </div>
                </div>

                <asp:Repeater ID="rptMarketplace" runat="server">
                    <HeaderTemplate><div class="crop-grid"></HeaderTemplate>
                    <ItemTemplate>
                        <div class="crop-card">
                            <img src='<%# ResolveCropImage(Eval("PhotoPath")) %>'
                                 alt='<%# Eval("CropName") %>' class="crop-img"
                                 onerror="this.style.display='none';" />
                            <div class="crop-body">
                                <div class="crop-name"><%# Eval("CropName") %></div>
                                <div class="crop-meta">Qty: <%# Eval("Quantity") %> <%# Eval("Unit") %> • Farmer: <%# Eval("FarmerName") %></div>
                                <div class="crop-price">LKR <%# Eval("PricePerUnit", "{0:N2}") %> / <%# Eval("Unit") %></div>
                            </div>
                        </div>
                    </ItemTemplate>
                    <FooterTemplate></div></FooterTemplate>
                </asp:Repeater>
            </section>
            <!-- Officer Recommendations (Read-Only) -->
            <section class="panel">
                <div class="panel-header">
                    <div>
                        <span class="panel-tag">Expert Advisory</span>
                        <h2>Officer Recommendations for You</h2>
                    </div>
                    <span class="readonly-badge">Read-Only</span>
                </div>

                <div class="grid-wrap">
                    <asp:GridView ID="gvFarmerRecommendations" runat="server" AutoGenerateColumns="False" CssClass="gridview"
                        EmptyDataText="No recommendations available for your account.">
                        <Columns>
                            <asp:BoundField DataField="LogId" HeaderText="Log ID" />
                            <asp:BoundField DataField="OfficerId" HeaderText="Officer ID" />
                            <asp:BoundField DataField="Details" HeaderText="Recommendation Details" />
                        </Columns>
                    </asp:GridView>
                </div>
            </section>
        </main>
    </form>
</body>
</html>