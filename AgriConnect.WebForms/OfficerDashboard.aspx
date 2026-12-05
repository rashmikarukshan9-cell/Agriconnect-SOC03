<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="OfficerDashboard.aspx.cs" Inherits="AgriConnect.WebForms.OfficerDashboard" Async="true" %>
<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Agricultural Officer Dashboard | AgriConnect</title>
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
            --danger-red: #b83227;
            --danger-hover: #96251c;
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
            background: linear-gradient(105deg, rgba(21, 46, 25, 0.96) 0%, rgba(37, 82, 44, 0.90) 60%, rgba(30, 91, 138, 0.86) 100%);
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

        .action-group { display: flex; gap: 6px; flex-wrap: wrap; }

        .btn-approve {
            background-color: var(--leaf-accent);
            color: #ffffff;
            border: none;
            padding: 6px 11px;
            border-radius: 6px;
            font-size: 0.8rem;
            font-weight: 600;
            cursor: pointer;
        }
        .btn-approve:hover { background-color: var(--forest-mid); }

        .btn-reject {
            background-color: var(--danger-red);
            color: #ffffff;
            border: none;
            padding: 6px 11px;
            border-radius: 6px;
            font-size: 0.8rem;
            font-weight: 600;
            cursor: pointer;
        }
        .btn-reject:hover { background-color: var(--danger-hover); }

        .btn-stock {
            background-color: var(--info-blue);
            color: #ffffff;
            border: none;
            padding: 6px 11px;
            border-radius: 6px;
            font-size: 0.8rem;
            font-weight: 600;
            cursor: pointer;
        }
        .btn-stock:hover { background-color: #144266; }

        /* Two-Column Layout */
        .two-col {
            display: grid;
            grid-template-columns: 1fr 1.4fr;
            gap: 22px;
            margin-bottom: 24px;
        }
        .two-col .panel { margin-bottom: 0; }

        .form-group { display: flex; flex-direction: column; margin-bottom: 14px; }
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
            transition: background-color 0.2s ease;
        }
        .btn-primary:hover { background-color: var(--forest-dark); }

        @media (max-width: 980px) {
            .kpi-grid, .two-col { grid-template-columns: 1fr; }
        }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <header class="topbar">
            <div>
                <span class="brand-title">AgriConnect</span>
                <span class="brand-sub">Agricultural Officer Verification &amp; Field Portal</span>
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
                    <span class="hero-pill">Field &amp; Supply Oversight</span>
                    <h1>Welcome, <asp:Label ID="lblOfficerName" runat="server" Text="Officer"></asp:Label></h1>
                    <p>
                        Officer ID: <strong><asp:Label ID="lblOfficerId" runat="server" Text="-"></asp:Label></strong> —
                        Review pending farmer supply requests, verify supplier quotations, check supplier stock, and log inspection reports.
                    </p>
                </div>
                <div>
                    <asp:Button ID="btnRefreshAll" runat="server" Text="Refresh All" CssClass="btn-gold" OnClick="btnRefreshAll_Click" />
                </div>
            </div>
        </section>

        <main class="container">
            <section class="kpi-grid">
                <div class="kpi-card">
                    <div class="kpi-label">Pending Supply Requests</div>
                    <div class="kpi-value"><asp:Label ID="lblPendingReqCount" runat="server" Text="0"></asp:Label></div>
                    <div class="kpi-note">Awaiting officer approval</div>
                </div>
                <div class="kpi-card gold">
                    <div class="kpi-label">Pending Supplier Quotations</div>
                    <div class="kpi-value"><asp:Label ID="lblPendingQuoteCount" runat="server" Text="0"></asp:Label></div>
                    <div class="kpi-note">Awaiting officer review</div>
                </div>
                <div class="kpi-card blue">
                    <div class="kpi-label">Inspection Reports</div>
                    <div class="kpi-value"><asp:Label ID="lblReportCount" runat="server" Text="0"></asp:Label></div>
                    <div class="kpi-note">Submitted field reports</div>
                </div>
            </section>

            <asp:Label ID="lblStatus" runat="server" CssClass="status-msg" Visible="false"></asp:Label>

            <!-- 1. Pending Supplier Quotations GridView -->
            <section class="panel">
                <div class="panel-header">
                    <div>
                        <span class="panel-tag">Quotation Verification</span>
                        <h2>Incoming Supplier Quotations (Pending Approval)</h2>
                    </div>
                </div>

                <div class="grid-wrap">
                    <asp:GridView ID="gvQuotations" runat="server" AutoGenerateColumns="False" CssClass="gridview"
                        DataKeyNames="QuotationID" EmptyDataText="No pending supplier quotations to review."
                        OnRowCommand="gvQuotations_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="QuotationID" HeaderText="Quotation ID" />
                            <asp:BoundField DataField="SupplierID" HeaderText="Supplier ID" />
                            <asp:BoundField DataField="RequestID" HeaderText="Request ID" />
                            <asp:BoundField DataField="ProposedPrice" HeaderText="Proposed Price" DataFormatString="{0:N2}" />
                            <asp:BoundField DataField="AssignedOfficerID" HeaderText="Assigned Officer" />
                            <asp:BoundField DataField="Status" HeaderText="Status" />
                            <asp:TemplateField HeaderText="Actions">
                                <ItemTemplate>
                                    <div class="action-group">
                                        <asp:Button ID="btnAssignQuote" runat="server" Text="Assign to Me"
    CommandName="AssignQuote" CommandArgument='<%# Eval("QuotationID") %>'
    CssClass="btn-stock" />
                                        <asp:Button ID="btnApproveQuote" runat="server" Text="Approve"
                                            CommandName="ApproveQuote" CommandArgument='<%# Eval("QuotationID") %>'
                                            CssClass="btn-approve" />
                                        <asp:Button ID="btnRejectQuote" runat="server" Text="Reject"
                                            CommandName="RejectQuote" CommandArgument='<%# Eval("QuotationID") %>'
                                            CssClass="btn-reject" />
                                        <asp:Button ID="btnViewStock" runat="server" Text="View Stock"
                                            CommandName="ViewStock" CommandArgument='<%# Eval("SupplierID") %>'
                                            CssClass="btn-stock" />
                                    </div>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </section>

            <!-- 2. Pending Supply Requests GridView -->
            <section class="panel">
                <div class="panel-header">
                    <div>
                        <span class="panel-tag">Farmer Demand</span>
                        <h2>Pending Supply Requests</h2>
                    </div>
                </div>

                <div class="grid-wrap">
                    <asp:GridView ID="gvRequests" runat="server" AutoGenerateColumns="False" CssClass="gridview"
                        DataKeyNames="RequestID" EmptyDataText="No pending supply requests found."
                        OnRowCommand="gvRequests_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="RequestID" HeaderText="Request ID" />
                            <asp:BoundField DataField="FarmerID" HeaderText="Farmer ID" />
                            <asp:BoundField DataField="ItemName" HeaderText="Item Name" />
                            <asp:BoundField DataField="Quantity" HeaderText="Quantity" />
                            <asp:BoundField DataField="AssignedOfficerID" HeaderText="Assigned Officer" />
                            <asp:BoundField DataField="Status" HeaderText="Status" />
                            <asp:TemplateField HeaderText="Action">
                                <ItemTemplate>
                                    <div class="action-group">
    <asp:Button ID="btnAssignReq" runat="server" Text="Assign to Me"
        CommandName="AssignRequest" CommandArgument='<%# Eval("RequestID") %>'
        CssClass="btn-stock" />
                                    <asp:Button ID="btnApproveReq" runat="server" Text="Approve Request"
                                        CommandName="ApproveRequest" CommandArgument='<%# Eval("RequestID") %>'
                                        CssClass="btn-approve" />
                                    <asp:Button ID="btnRejectReq" runat="server" Text="Reject Request"
                CommandName="RejectRequest" CommandArgument='<%# Eval("RequestID") %>'
                CssClass="btn-reject" />
                                        </div>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </section>

            <!-- 3. Read-Only Supplier Inventory View -->
            <section class="panel">
                <div class="panel-header">
                    <div>
                        <span class="panel-tag">Stock Verification</span>
                        <h2>Supplier Inventory — <asp:Label ID="lblSelectedSupplierStock" runat="server" Text="Select a Supplier via 'View Stock'"></asp:Label></h2>
                    </div>
                    <span class="readonly-badge">Read-Only</span>
                </div>

                <div class="grid-wrap">
                    <asp:GridView ID="gvSupplierInventory" runat="server" AutoGenerateColumns="False" CssClass="gridview"
                        DataKeyNames="SupplyID" EmptyDataText="Click 'View Stock' on any supplier quotation above to inspect their inventory.">
                        <Columns>
                            <asp:BoundField DataField="SupplyID" HeaderText="Supply ID" />
                            <asp:BoundField DataField="ItemName" HeaderText="Item Name" />
                            <asp:BoundField DataField="Quantity" HeaderText="Available Qty" />
                            <asp:BoundField DataField="Unit" HeaderText="Unit" />
                            <asp:BoundField DataField="Price" HeaderText="Unit Price" DataFormatString="{0:N2}" />
                        </Columns>
                    </asp:GridView>
                </div>
            </section>

            <!-- 4. Add Inspection Report & Submitted Reports -->
            <div class="two-col">
                <section class="panel">
                    <div class="panel-header">
                        <div>
                            <span class="panel-tag">Field Documentation</span>
                            <h2>Add Inspection Report</h2>
                        </div>
                    </div>

                    <div class="form-group">
                        <label for="txtReportTitle">Report Title *</label>
                        <asp:TextBox ID="txtReportTitle" runat="server" CssClass="form-control" placeholder="e.g., Soil & Crop Quality Inspection"></asp:TextBox>
                    </div>
                    <div class="form-group">
                        <label for="ddlReportStatus">Status</label>
                        <asp:DropDownList ID="ddlReportStatus" runat="server" CssClass="form-control">
                            <asp:ListItem Value="Approved" Text="Approved"></asp:ListItem>
                            <asp:ListItem Value="Pending Follow-up" Text="Pending Follow-up"></asp:ListItem>
                            <asp:ListItem Value="Flagged" Text="Flagged"></asp:ListItem>
                        </asp:DropDownList>
                    </div>

                    <asp:Button ID="btnAddReport" runat="server" Text="Submit Inspection Report" CssClass="btn-primary" OnClick="btnAddReport_Click" />
                </section>

                <section class="panel">
                    <div class="panel-header">
                        <div>
                            <span class="panel-tag">Archive</span>
                            <h2>Inspection Reports</h2>
                        </div>
                    </div>

                    <div class="grid-wrap">
                        <asp:GridView ID="gvReports" runat="server" AutoGenerateColumns="False" CssClass="gridview"
                            DataKeyNames="ReportID" EmptyDataText="No inspection reports found.">
                            <Columns>
                                <asp:BoundField DataField="ReportID" HeaderText="Report ID" />
                                <asp:BoundField DataField="Title" HeaderText="Title" />
                                <asp:BoundField DataField="Status" HeaderText="Status" />
                                <asp:BoundField DataField="Date" HeaderText="Date" />
                            </Columns>
                        </asp:GridView>
                    </div>
                </section>
            </div>
            <!-- 5. Compliance & Suitability Check + Monitoring Summary -->
            <div class="two-col">
                <section class="panel">
                    <div class="panel-header">
                        <div>
                            <span class="panel-tag">Compliance Monitoring</span>
                            <h2>Record Compliance &amp; Suitability Check</h2>
                        </div>
                    </div>

                    <div class="form-group">
                        <label for="txtComplianceRequestId">Request ID *</label>
                        <asp:TextBox ID="txtComplianceRequestId" runat="server" CssClass="form-control" placeholder="e.g., R-3ED8D"></asp:TextBox>
                    </div>
                    <div class="form-group">
                        <label for="ddlComplianceStatus">Compliance Status *</label>
                        <asp:DropDownList ID="ddlComplianceStatus" runat="server" CssClass="form-control">
                            <asp:ListItem Value="Compliant" Text="Compliant"></asp:ListItem>
                            <asp:ListItem Value="Non-Compliant" Text="Non-Compliant"></asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="form-group">
                        <label for="txtSuitabilityNotes">Suitability Notes</label>
                        <asp:TextBox ID="txtSuitabilityNotes" runat="server" CssClass="form-control" placeholder="e.g., Quantity, item suitability, and delivery location verified"></asp:TextBox>
                    </div>

                    <asp:Button ID="btnSubmitCompliance" runat="server" Text="Save Compliance Check" CssClass="btn-primary" OnClick="btnSubmitCompliance_Click" />
                </section>

                <section class="panel">
                    <div class="panel-header">
                        <div>
                            <span class="panel-tag">Audit &amp; Oversight</span>
                            <h2>Compliance Monitoring Summary</h2>
                        </div>
                    </div>

                    <p style="margin-bottom: 10px;"><strong>Recorded Compliance Checks:</strong> <asp:Label ID="lblComplianceChecksCount" runat="server" Text="0"></asp:Label></p>
                    <p style="margin-bottom: 10px;"><strong>Pending Supply Requests:</strong> <asp:Label ID="lblCompPendingReq" runat="server" Text="0"></asp:Label></p>
                    <p style="margin-bottom: 10px;"><strong>Pending Quotations:</strong> <asp:Label ID="lblCompPendingQuote" runat="server" Text="0"></asp:Label></p>
                    <p><strong>Total Inspection Reports:</strong> <asp:Label ID="lblCompTotalReports" runat="server" Text="0"></asp:Label></p>
                </section>
            </div>

            <!-- 6. Officer Recommendations -->
            <div class="two-col" style="margin-top: 24px;">
                <section class="panel">
                    <div class="panel-header">
                        <div>
                            <span class="panel-tag">Advisory</span>
                            <h2>Add Officer Recommendation</h2>
                        </div>
                    </div>

                    <div class="form-group">
                        <label for="ddlTargetType">Target Type</label>
                        <asp:DropDownList ID="ddlTargetType" runat="server" CssClass="form-control">
                            <asp:ListItem Value="SupplyRequest" Text="SupplyRequest"></asp:ListItem>
                            <asp:ListItem Value="Quotation" Text="Quotation"></asp:ListItem>
                            <asp:ListItem Value="Farmer" Text="Farmer"></asp:ListItem>
                            <asp:ListItem Value="Supplier" Text="Supplier"></asp:ListItem>
                            <asp:ListItem Value="General" Text="General"></asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="form-group">
                        <label for="txtTargetId">Target ID</label>
                        <asp:TextBox ID="txtTargetId" runat="server" CssClass="form-control" placeholder="e.g., R-3ED8D or Q-40DAE"></asp:TextBox>
                    </div>
                    <div class="form-group">
                        <label for="txtRecommendationText">Recommendation *</label>
                        <asp:TextBox ID="txtRecommendationText" runat="server" CssClass="form-control" placeholder="e.g., Use certified seeds and verify batch quality before dispatch"></asp:TextBox>
                    </div>

                    <asp:Button ID="btnAddRecommendation" runat="server" Text="Submit Recommendation" CssClass="btn-primary" OnClick="btnAddRecommendation_Click" />
                </section>

                <section class="panel">
                    <div class="panel-header">
                        <div>
                            <span class="panel-tag">Advisory Log</span>
                            <h2>Submitted Recommendations</h2>
                        </div>
                    </div>

                    <div class="grid-wrap">
                        <asp:GridView ID="gvRecommendations" runat="server" AutoGenerateColumns="False" CssClass="gridview"
                            EmptyDataText="No recommendations recorded yet.">
                            <Columns>
                                <asp:BoundField DataField="LogId" HeaderText="Log ID" />
                                <asp:BoundField DataField="OfficerId" HeaderText="Officer ID" />
                                <asp:BoundField DataField="Details" HeaderText="Recommendation Details" />
                            </Columns>
                        </asp:GridView>
                    </div>
                </section>
            </div>
            <!-- 7. Complaints & Low-Rating Feedbacks -->
            <section class="panel" style="margin-top: 24px;">
                <div class="panel-header">
                    <div>
                        <span class="panel-tag">Escalations &amp; Ratings</span>
                        <h2>Complaints &amp; Low-Rating Feedbacks</h2>
                    </div>
                    <asp:Button ID="btnRefreshComplaints" runat="server" Text="Refresh Complaints"
                        CssClass="btn-primary" OnClick="btnRefreshComplaints_Click" />
                </div>

                <asp:Label ID="lblComplaintsError" runat="server" CssClass="status-msg" Visible="false"></asp:Label>

                <div class="grid-wrap">
                    <asp:GridView ID="gvComplaints" runat="server" AutoGenerateColumns="False" CssClass="gridview"
                        EmptyDataText="No complaints or low-rating feedbacks found.">
                        <Columns>
                            <asp:BoundField DataField="FeedbackID" HeaderText="ID" />
                            <asp:BoundField DataField="UserName" HeaderText="Name" />
                            <asp:BoundField DataField="UserRole" HeaderText="Role" />
                            <asp:BoundField DataField="Rating" HeaderText="Rating" />
                            <asp:BoundField DataField="Comment" HeaderText="Complaint / Comment" />
                            <asp:BoundField DataField="SubmittedAt" HeaderText="Submitted At" />
                        </Columns>
                    </asp:GridView>
                </div>
            </section>
        </main>
    </form>
</body>
</html>