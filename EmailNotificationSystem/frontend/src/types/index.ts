export interface ApplicationRequest {
  applicantName: string;
  applicantEmail: string;
  applicationType: string;
  additionalData: Record<string, any>;
}

export interface ApplicationResponse {
  applicationId: string;
  status: string;
  createdAt: string;
}

export interface ApiError {
  message: string;
  details?: string;
}
