import React, { useState, useEffect } from 'react';
import { format } from 'date-fns';
import { adminService } from '../services/adminApi';
import { EmailAudit } from '../types';

const EmailAuditTable: React.FC = () => {
  const [emailAudits, setEmailAudits] = useState<EmailAudit[]>([]);
  const [loading, setLoading] = useState(true);
  const [filter, setFilter] = useState<string>('');
  const [statusFilter, setStatusFilter] = useState<string>('');

  useEffect(() => {
    const fetchAudits = async () => {
      setLoading(true);
      try {
        const audits = await adminService.getEmailAudit();
        setEmailAudits(audits);
      } catch (error) {
        console.error('Failed to fetch email audits:', error);
      } finally {
        setLoading(false);
      }
    };

    fetchAudits();
  }, []);

  const filteredAudits = emailAudits.filter(audit => {
    const matchesSearch = audit.emailId.toLowerCase().includes(filter.toLowerCase()) ||
                         audit.details?.toLowerCase().includes(filter.toLowerCase());
    const matchesStatus = statusFilter === '' || audit.status === statusFilter;
    return matchesSearch && matchesStatus;
  });

  const getStatusBadge = (status: string) => {
    const baseClasses = "inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium";
    
    switch (status.toLowerCase()) {
      case 'completed':
        return `${baseClasses} bg-green-100 text-green-800`;
      case 'failed':
        return `${baseClasses} bg-red-100 text-red-800`;
      case 'processing':
        return `${baseClasses} bg-yellow-100 text-yellow-800`;
      case 'initiated':
        return `${baseClasses} bg-blue-100 text-blue-800`;
      case 'created':
        return `${baseClasses} bg-purple-100 text-purple-800`;
      default:
        return `${baseClasses} bg-gray-100 text-gray-800`;
    }
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center h-64">
        <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-blue-600"></div>
      </div>
    );
  }

  return (
    <div className="space-y-4">
      <div className="flex justify-between items-center">
        <h2 className="text-2xl font-bold text-gray-900">Email Audit Log</h2>
      </div>

      {/* Filters */}
      <div className="flex space-x-4 mb-6">
        <div className="flex-1">
          <input
            type="text"
            placeholder="Search by email ID or details..."
            value={filter}
            onChange={(e) => setFilter(e.target.value)}
            className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500"
          />
        </div>
        <div>
          <select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            className="px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500"
          >
            <option value="">All Statuses</option>
            <option value="Initiated">Initiated</option>
            <option value="Created">Created</option>
            <option value="Processing">Processing</option>
            <option value="Completed">Completed</option>
            <option value="Failed">Failed</option>
          </select>
        </div>
      </div>

      {/* Table */}
      <div className="bg-white shadow overflow-hidden sm:rounded-md">
        <ul className="divide-y divide-gray-200">
          {filteredAudits.length === 0 ? (
            <li className="px-6 py-8 text-center text-gray-500">
              No email audit records found.
            </li>
          ) : (
            filteredAudits.map((audit, index) => (
              <li key={`${audit.emailId}-${index}`} className="px-6 py-4">
                <div className="flex items-center justify-between">
                  <div className="flex-1 min-w-0">
                    <div className="flex items-center space-x-3">
                      <span className={getStatusBadge(audit.status)}>
                        {audit.status}
                      </span>
                      <span className="text-sm font-medium text-gray-900 truncate">
                        {audit.emailId}
                      </span>
                    </div>
                    {audit.details && (
                      <p className="mt-1 text-sm text-gray-500">{audit.details}</p>
                    )}
                  </div>
                  <div className="flex-shrink-0 text-sm text-gray-500">
                    {format(new Date(audit.createdAt), 'MMM dd, yyyy HH:mm:ss')}
                  </div>
                </div>
              </li>
            ))
          )}
        </ul>
      </div>

      {/* Pagination would go here in a real application */}
      <div className="flex justify-between items-center mt-6">
        <p className="text-sm text-gray-700">
          Showing {filteredAudits.length} of {emailAudits.length} results
        </p>
      </div>
    </div>
  );
};

export default EmailAuditTable;
