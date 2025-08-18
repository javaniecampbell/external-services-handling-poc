export interface Application {
  id: string;
  applicantName: string;
  applicantEmail: string;
  applicationType: string;
  status: string;
  createdAt: string;
  updatedAt: string;
}

export interface EmailAudit {
  emailId: string;
  status: string;
  details?: string;
  createdAt: string;
}

export interface EmailStats {
  totalEmails: number;
  completed: number;
  failed: number;
  processing: number;
  successRate: number;
}
