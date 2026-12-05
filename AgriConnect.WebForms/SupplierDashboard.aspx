<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="SupplierDashboard.aspx.cs" Inherits="AgriConnect.WebForms.SupplierDashboard" Async="true" %>
<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Supplier Dashboard | AgriConnect</title>
    <style>
        :root {
            --forest-dark: #152e19;
            --forest-mid: #25522c;
            --leaf-accent: #3d8230;
            --leaf-light: #eaf4e7;
            --gold-accent: #d49b35;
            --gold-hover: #be8623;
            --bg-cream: #f4f7f1;
            --card-white: #ffffff;
            --text-main: #1b261c;
            --text-sub: #566658;
            --border-color: #dce5d8;
            --info-blue: #1e5b8a;
            --teal-badge: #1b6b5a;
        }

        * { box-sizing: border-box; margin: 0; padding: 0; }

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
            background: linear-gradient(105deg, rgba(21, 46, 25, 0.96) 0%, rgba(37, 82, 44, 0.90) 60%, rgba(27, 85, 73, 0.88) 100%);
            color: #ffffff;
            padding: 30px 28px;
            border-bottom: 4px solid var(--gold-accent);
        }
        .hero-inner {
            max-width: 1280px;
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

        /* Container & KPIs */
        .container { max-width: 1280px; margin: 26px auto 44px; padding: 0 24px; }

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

        /* Panels */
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

        .btn-select {
            background-color: var(--teal-badge);
            color: #ffffff;
            border: none;
            padding: 6px 12px;
            border-radius: 6px;
            font-size: 0.82rem;
            font-weight: 600;
            cursor: pointer;
        }
        .btn-select:hover { background-color: var(--forest-dark); }

        /* Two-Column Forms & Lists */
        .two-col {
            display: grid;
            grid-template-columns: repeat(2, 1fr);
            gap: 22px;
            margin-bottom: 24px;
        }
        .two-col .panel { margin-bottom: 0; }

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

        @media (max-width: 980px) {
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
                <span class="brand-sub">Supplier Supply Chain &amp; Quotation Portal</span>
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
                    <span class="hero-pill">Verified Supplier Workspace</span>
                    <h1>Welcome, <asp:Label ID="lblSupplierName" runat="server" Text="Supplier"></asp:Label></h1>
                    <p>
                        Supplier ID: <strong><asp:Label ID="lblSupplierId" runat="server" Text="-"></asp:Label></strong> —
                        View incoming farmer supply requests, submit price quotations, track farmer confirmations, and manage inventory.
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
                    <div class="kpi-label">Incoming Supply Requests</div>
                    <div class="kpi-value"><asp:Label ID="lblRequestCount" runat="server" Text="0"></asp:Label></div>
                    <div class="kpi-note">Assigned to you or open requests</div>
                </div>
                <div class="kpi-card gold">
                    <div class="kpi-label">Quotations Submitted</div>
                    <div class="kpi-value"><asp:Label ID="lblQuotationCount" runat="server" Text="0"></asp:Label></div>
                    <div class="kpi-note">Includes officer &amp; farmer statuses</div>
                </div>
                <div class="kpi-card blue">
                    <div class="kpi-label">Inventory Items</div>
                    <div class="kpi-value"><asp:Label ID="lblInventoryCount" runat="server" Text="0"></asp:Label></div>
                    <div class="kpi-note">Active stock in your catalog</div>
                </div>
            </section>

            <asp:Label ID="lblStatus" runat="server" CssClass="status-msg" Visible="false"></asp:Label>
            <!-- Regional Supply Request Notifications -->
            <section class="panel">
                <div class="panel-header">
                    <div>
                        <span class="panel-tag">Regional Alerts</span>
                        <h2>Regional Supply Request Notifications</h2>
                    </div>
                    <span class="readonly-badge">
                        <asp:Label ID="lblNotificationCount" runat="server" Text="0 Alerts"></asp:Label>
                    </span>
                </div>

                <div class="grid-wrap">
                    <asp:GridView ID="gvNotifications" runat="server" AutoGenerateColumns="False" CssClass="gridview"
                        EmptyDataText="No regional supply request notifications in your area.">
                        <Columns>
                            <asp:BoundField DataField="RequestID" HeaderText="Request ID" />
                            <asp:BoundField DataField="ItemName" HeaderText="Item Name" />
                            <asp:BoundField DataField="Quantity" HeaderText="Qty" />
                            <asp:BoundField DataField="Location" HeaderText="Region" />
                            <asp:BoundField DataField="PreferredDate" HeaderText="Preferred Date" />
                            <asp:BoundField DataField="NotifiedAt" HeaderText="Notified At" />
                            <asp:BoundField DataField="Message" HeaderText="Notification Message" />
                        </Columns>
                    </asp:GridView>
                </div>
            </section>

            <!-- Incoming Supply Requests GridView -->
            <section class="panel">
                <div class="panel-header">
                    <div>
                        <span class="panel-tag">Farmer Demand</span>
                        <h2>Incoming Supply Requests</h2>
                    </div>
                </div>

                <div class="grid-wrap">
                    <asp:GridView ID="gvRequests" runat="server" AutoGenerateColumns="False" CssClass="gridview"
                        DataKeyNames="RequestID" EmptyDataText="No supply requests available right now."
                        OnRowCommand="gvRequests_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="RequestID" HeaderText="Request ID" />
                            <asp:BoundField DataField="FarmerID" HeaderText="Farmer ID" />
                            <asp:BoundField DataField="ItemName" HeaderText="Item Name" />
                            <asp:BoundField DataField="Quantity" HeaderText="Requested Qty" />
                            <asp:BoundField DataField="Location" HeaderText="Delivery Location" />
                            <asp:BoundField DataField="PreferredDate" HeaderText="Preferred Date" />
                            <asp:BoundField DataField="Status" HeaderText="Status" />
                            <asp:TemplateField HeaderText="Quotation">
                                <ItemTemplate>
                                    <asp:Button ID="btnQuoteRequest" runat="server" Text="Quote This"
                                        CommandName="SelectRequest" CommandArgument='<%# Eval("RequestID") %>'
                                        CssClass="btn-select"
                                        Visible='<%# Convert.ToString(Eval("Status")).Trim() == "Approved by Officer" %>' />
                                    <asp:Label ID="lblNotApproved" runat="server" Text="Officer Approval Required"
                                        Visible='<%# Convert.ToString(Eval("Status")).Trim() != "Approved by Officer" %>' />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </section>

            <!-- Submit Quotation & Add Inventory Item -->
            <div class="two-col">
                <section class="panel">
                    <div class="panel-header">
                        <div>
                            <span class="panel-tag">Send Offer</span>
                            <h2>Submit Quotation</h2>
                        </div>
                    </div>

                    <div class="form-grid">
                        <div class="form-group">
                            <label for="txtRequestId">Request ID *</label>
                            <asp:TextBox ID="txtRequestId" runat="server" CssClass="form-control" placeholder="e.g., R-10A2B"></asp:TextBox>
                        </div>
                        <div class="form-group">
                            <label for="txtProposedPrice">Proposed Price *</label>
                            <asp:TextBox ID="txtProposedPrice" runat="server" CssClass="form-control" placeholder="e.g., 4500.00"></asp:TextBox>
                        </div>
                        <div class="form-group">
                            <label for="txtStockQuantity">Stock Quantity</label>
                            <asp:TextBox ID="txtStockQuantity" runat="server" CssClass="form-control" TextMode="Number" placeholder="e.g., 100"></asp:TextBox>
                        </div>
                        <div class="form-group">
                            <label for="txtDeliveryEstimate">Delivery Estimate</label>
                            <asp:TextBox ID="txtDeliveryEstimate" runat="server" CssClass="form-control" placeholder="e.g., 3 Days"></asp:TextBox>
                        </div>
                    </div>

                    <asp:Button ID="btnSubmitQuotation" runat="server" Text="Submit Quotation" CssClass="btn-primary" OnClick="btnSubmitQuotation_Click" />
                </section>

                <section class="panel">
                    <div class="panel-header">
                        <div>
                            <span class="panel-tag">Stock Management</span>
                            <h2>Add Inventory Item</h2>
                        </div>
                    </div>

                    <div class="form-grid">
                        <div class="form-group">
                            <label for="txtInvItemName">Item Name *</label>
                            <asp:TextBox ID="txtInvItemName" runat="server" CssClass="form-control" placeholder="e.g., NPK Fertilizer"></asp:TextBox>
                        </div>
                        <div class="form-group">
                            <label for="txtInvQuantity">Quantity</label>
                            <asp:TextBox ID="txtInvQuantity" runat="server" CssClass="form-control" TextMode="Number" placeholder="e.g., 500"></asp:TextBox>
                        </div>
                        <div class="form-group">
                            <label for="ddlInvUnit">Unit</label>
    <asp:DropDownList ID="ddlInvUnit" runat="server" CssClass="form-control">
        <asp:ListItem Text="Kg" Value="Kg" />
        <asp:ListItem Text="Bags" Value="Bags" />
        <asp:ListItem Text="Liters" Value="Liters" />
        <asp:ListItem Text="Packets" Value="Packets" />
        <asp:ListItem Text="Tons" Value="Tons" />
    </asp:DropDownList>
                        </div>
                        <div class="form-group">
                            <label for="txtInvPrice">Price</label>
                            <asp:TextBox ID="txtInvPrice" runat="server" CssClass="form-control" placeholder="e.g., 3200.00"></asp:TextBox>
                        </div>
                    </div>
                    <asp:HiddenField ID="hfEditingSupplyId" runat="server" />
                    <asp:Button ID="btnAddInventory" runat="server" Text="Add to Inventory" CssClass="btn-primary" OnClick="btnAddInventory_Click" />
                    <asp:Button ID="btnUpdateInventory" runat="server" Text="Update Inventory" CssClass="btn-primary" Visible="false" OnClick="btnUpdateInventory_Click" />
                    <asp:Button ID="btnCancelEditInventory" runat="server" Text="Cancel" CssClass="btn-primary" Visible="false" OnClick="btnCancelEditInventory_Click" />
                </section>
            </div>
            <!-- Confirmed Orders & Delivery Status GridView -->
            <section class="panel">
                <div class="panel-header">
                    <div>
                        <span class="panel-tag">Fulfillment &amp; Dispatch</span>
                        <h2>Confirmed Orders &amp; Delivery Status</h2>
                    </div>
                </div>

                <div class="grid-wrap">
                    <asp:GridView ID="gvDeliveries" runat="server" AutoGenerateColumns="False" CssClass="gridview"
                        DataKeyNames="RequestID" EmptyDataText="No confirmed orders for delivery yet."
                        OnRowCommand="gvDeliveries_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="RequestID" HeaderText="Request ID" />
                            <asp:BoundField DataField="QuotationID" HeaderText="Quotation ID" />
                            <asp:BoundField DataField="FarmerID" HeaderText="Farmer ID" />
                            <asp:BoundField DataField="ItemName" HeaderText="Item Name" />
                            <asp:BoundField DataField="Quantity" HeaderText="Quantity" />
                            <asp:BoundField DataField="Location" HeaderText="Delivery Location" />
                            <asp:BoundField DataField="PreferredDate" HeaderText="Preferred Date" />
                            <asp:BoundField DataField="Status" HeaderText="Delivery Status" />
                            <asp:TemplateField HeaderText="Update Delivery">
                                <ItemTemplate>
                                    <asp:Button ID="btnMarkDispatched" runat="server" Text="Mark Dispatched"
                                        CommandName="SetDispatched" CommandArgument='<%# Eval("RequestID") %>'
                                        CssClass="btn-select"
                                        Visible='<%# Eval("Status").ToString() == "Order Confirmed" %>' />
                                    <asp:Button ID="btnMarkDelivered" runat="server" Text="Mark Delivered"
                                        CommandName="SetDelivered" CommandArgument='<%# Eval("RequestID") %>'
                                        CssClass="btn-select"
                                        Visible='<%# Eval("Status").ToString() == "Dispatched" || Eval("Status").ToString() == "In Transit" %>' />
                                    <asp:Label ID="lblCompleted" runat="server" Text="Delivered ✓"
                                        Visible='<%# Eval("Status").ToString() == "Delivered" %>' />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </section>

            <!-- Submitted Quotations GridView -->
            <section class="panel">
                <div class="panel-header">
                    <div>
                        <span class="panel-tag">Offers &amp; Farmer Responses</span>
                        <h2>My Quotations &amp; Statuses</h2>
                    </div>
                </div>

                <div class="grid-wrap">
                    <asp:GridView ID="gvQuotations" runat="server" AutoGenerateColumns="False" CssClass="gridview"
                        DataKeyNames="QuotationID" EmptyDataText="No quotations submitted yet.">
                        <Columns>
                            <asp:BoundField DataField="QuotationID" HeaderText="Quotation ID" />
                            <asp:BoundField DataField="RequestID" HeaderText="Request ID" />
                            <asp:BoundField DataField="ProposedPrice" HeaderText="Proposed Price" DataFormatString="{0:N2}" />
                            <asp:BoundField DataField="StockQuantity" HeaderText="Stock Qty" />
                            <asp:BoundField DataField="DeliveryEstimate" HeaderText="Delivery Estimate" />
                            <asp:BoundField DataField="Status" HeaderText="Status" />
                        </Columns>
                    </asp:GridView>
                </div>
            </section>

            <!-- Supplier Inventory GridView -->
            <section class="panel">
                <div class="panel-header">
                    <div>
                        <span class="panel-tag">Warehouse Stock</span>
                        <h2>My Inventory</h2>
                    </div>
                </div>

                <div class="grid-wrap">
                    <asp:GridView ID="gvInventory" runat="server" AutoGenerateColumns="False" CssClass="gridview"
                        DataKeyNames="SupplyID" EmptyDataText="No inventory items found."
                        OnRowCommand="gvInventory_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="SupplyID" HeaderText="Supply ID" />
                            <asp:BoundField DataField="ItemName" HeaderText="Item Name" />
                            <asp:BoundField DataField="Quantity" HeaderText="Quantity" />
                            <asp:BoundField DataField="Unit" HeaderText="Unit" />
                            <asp:BoundField DataField="Price" HeaderText="Price" DataFormatString="{0:N2}" />
                            <asp:TemplateField HeaderText="Actions">
                                <ItemTemplate>
                                    <asp:Button ID="btnEditInventory" runat="server" Text="Edit"
                                        CommandName="EditInventory" CommandArgument='<%# Eval("SupplyID") %>'
                                        CssClass="btn-select" />
                                    <asp:Button ID="btnDeleteInventory" runat="server" Text="Delete"
                                        CommandName="DeleteInventory" CommandArgument='<%# Eval("SupplyID") %>'
                                        CssClass="btn-select"
                                        OnClientClick="return confirm('Are you sure you want to delete this inventory item?');" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </section>
            <!-- Relevant Officer Recommendations (Read-Only) -->
            <section class="panel">
                <div class="panel-header">
                    <div>
                        <span class="panel-tag">Officer Guidance</span>
                        <h2>Relevant Officer Recommendations</h2>
                    </div>
                    <span class="readonly-badge">Read-Only</span>
                </div>

                <div class="grid-wrap">
                    <asp:GridView ID="gvSupplierRecommendations" runat="server" AutoGenerateColumns="False" CssClass="gridview"
                        EmptyDataText="No recommendations applicable to your quotations or supply items.">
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