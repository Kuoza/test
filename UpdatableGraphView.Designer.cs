namespace Karst
{
    partial class UpdatableGraphView
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.archiveToolHost = new System.Windows.Forms.Integration.ElementHost();
            this.ArchiveControl = new Karst.GraphArchiveControl();
            this.ToolbarHost = new System.Windows.Forms.Integration.ElementHost();
            this.ToolbarChild = new Karst.GraphToolbarControl();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).BeginInit();
            this.splitContainer1.Panel1.SuspendLayout();
            this.splitContainer1.Panel2.SuspendLayout();
            this.splitContainer1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer2)).BeginInit();
            this.splitContainer2.Panel1.SuspendLayout();
            this.splitContainer2.Panel2.SuspendLayout();
            this.splitContainer2.SuspendLayout();
            this.SuspendLayout();
            // 
            // splitContainer1
            // 
            // 
            // splitContainer1.Panel1
            // 
            this.splitContainer1.Panel1.Controls.Add(this.archiveToolHost);
            // 
            // splitContainer2
            // 
            // 
            // splitContainer2.Panel1
            // 
            this.splitContainer2.Panel1.Controls.Add(this.ToolbarHost);
            // 
            // archiveToolHost
            // 
            this.archiveToolHost.Location = new System.Drawing.Point(12, 12);
            this.archiveToolHost.Name = "archiveToolHost";
            this.archiveToolHost.Size = new System.Drawing.Size(478, 40);
            this.archiveToolHost.TabIndex = 3;
            this.archiveToolHost.Text = "elementHost1";
            this.archiveToolHost.Child = this.ArchiveControl;
            // 
            // ToolbarHost
            // 
            this.ToolbarHost.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.ToolbarHost.BackColor = System.Drawing.Color.WhiteSmoke;
            this.ToolbarHost.Location = new System.Drawing.Point(15, 330);
            this.ToolbarHost.Name = "ToolbarHost";
            this.ToolbarHost.Size = new System.Drawing.Size(162, 65);
            this.ToolbarHost.TabIndex = 3;
            this.ToolbarHost.Text = "elementHost1";
            this.ToolbarHost.Child = this.ToolbarChild;
            // 
            // UpdatableGraphView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.ClientSize = new System.Drawing.Size(663, 396);
            this.Name = "UpdatableGraphView";
            this.Text = "UpdatableGraphView";
            this.splitContainer1.Panel1.ResumeLayout(false);
            this.splitContainer1.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).EndInit();
            this.splitContainer1.ResumeLayout(false);
            this.splitContainer2.Panel1.ResumeLayout(false);
            this.splitContainer2.Panel2.ResumeLayout(false);
            this.splitContainer2.Panel2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer2)).EndInit();
            this.splitContainer2.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Integration.ElementHost ToolbarHost;
        private GraphToolbarControl ToolbarChild;
        private System.Windows.Forms.Integration.ElementHost archiveToolHost;
        private GraphArchiveControl ArchiveControl;



    }
}