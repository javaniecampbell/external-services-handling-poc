import axios from 'axios';
import { Application, EmailAudit } from '../types';

const API_BASE_URL = process.env.REACT_APP_API_URL || 'https://localhost:7000/api';

const apiClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

export const adminService = {
  getApplications: async (): Promise<Application[]> => {
    const response = await apiClient.get('/admin/applications');
    return response.data;
  },

  getEmailAudit: async (applicationId?: string): Promise<EmailAudit[]> => {
    const params = applicationId ? { applicationId } : {};
    const response = await apiClient.get('/applications/emails/audit', { params });
    return response.data;
  },

  getEmailStats: async (): Promise<EmailStats> => {
    const response = await apiClient.get('/admin/email-stats');
    return response.data;
  },

  retryFailedEmail: async (emailId: string): Promise<void> => {
    await apiClient.post(`/admin/emails/${emailId}/retry`);
  }
};
