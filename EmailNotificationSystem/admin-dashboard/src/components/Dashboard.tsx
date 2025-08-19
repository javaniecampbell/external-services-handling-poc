// (Update with real-time features)
import React, { useState, useEffect } from 'react';
import { BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, Legend, PieChart, Pie, Cell, ResponsiveContainer } from 'recharts';
import { format } from 'date-fns';
import { adminService } from '../services/adminApi';
import { adminSignalRService, EmailStatsNotification } from '../services/adminSignalRService';
import { EmailAudit, EmailStats } from '../types';

const Dashboard: React.FC = () => {
  const [emailAudits, setEmailAudits] = useState<EmailAudit[]>([]);
  const [emailStats, setEmailStats] = useState<EmailStats | null>(null);
  const [loading, setLoading] = useState(true);
  const [refreshKey, setRefreshKey] = useState(0);
  const [connectionStatus, setConnectionStatus] = useState<string>('Connecting...');
  const [realtimeUpdates, setRealtimeUpdates] = useState<number>(0);

  useEffect(() => {
    const fetchData = async () => {
      setLoading(true);
      try {
        const [audits, stats] = await Promise.all([
          adminService.getEmailAudit(),
          adminService.getEmailStats()
        ]);
        setEmailAudits(audits);
        setEmailStats(stats);
      } catch (error) {
        console.error('Failed to fetch dashboard data:', error);
      } finally {
        setLoading(false);
      }
    };

    fetchData();
  }, [refreshKey]);

  useEffect(() => {
    // Initialize SignalR connection
    const initializeSignalR = async () => {
      try {
        await adminSignalRService.startConnection();
        setConnectionStatus('Connected');
      } catch (error) {
        setConnectionStatus('Failed to connect');
        console.error('Failed to initialize SignalR:', error);
      }
    };

    initializeSignalR();

    // Handle real-time email stats updates
    const handleEmailStatsUpdate = (stats: EmailStatsNotification) => {
      setEmailStats({
        totalEmails: stats.totalEmails,
        completed: stats.completed,
        failed: stats.failed,
        processing: stats.processing,
        successRate: stats.successRate
      });
      setRealtimeUpdates(prev => prev + 1);
    };

    // Handle real-time email status changes
    const handleEmailStatusChange = () => {
      // Refresh audit data
      setRefreshKey(prev => prev + 1);
      setRealtimeUpdates(prev => prev + 1);
    };

    // Handle new applications
    const handleApplicationCreated = () => {
      setRealtimeUpdates(prev => prev + 1);
    };

    adminSignalRService.on('emailStatsUpdated', handleEmailStatsUpdate);
    adminSignalRService.on('emailStatusChanged', handleEmailStatusChange);
    adminSignalRService.on('applicationCreated', handleApplicationCreated);

    return () => {
      adminSignalRService.off('emailStatsUpdated', handleEmailStatsUpdate);
      adminSignalRService.off('emailStatusChanged', handleEmailStatusChange);
      adminSignalRService.off('applicationCreated', handleApplicationCreated);
      adminSignalRService.stopConnection();
    };
  }, []);

  const handleRefresh = () => {
    setRefreshKey(prev => prev + 1);
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center h-64">
        <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-blue-600"></div>
      </div>
    );
  }

  // Prepare chart data
  const statusCounts = emailAudits.reduce((acc, audit) => {
    acc[audit.status] = (acc[audit.status] || 0) + 1;
    return acc;
  }, {} as Record<string, number>);

  const pieData = Object.entries(statusCounts).map(([status, count]) => ({
    name: status,
    value: count
  }));

  const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8'];

  // Timeline data for last 24 hours
  const timelineData = emailAudits
    .filter(audit => {
      const auditDate = new Date(audit.createdAt);
      const yesterday = new Date(Date.now() - 24 * 60 * 60 * 1000);
      return auditDate > yesterday;
    })
    .reduce((acc, audit) => {
      const hour = format(new Date(audit.createdAt), 'HH:00');
      const existing = acc.find(item => item.hour === hour);
      if (existing) {
        existing[audit.status] = (existing[audit.status] || 0) + 1;
      } else {
        acc.push({ hour, [audit.status]: 1 });
      }
      return acc;
    }, [] as any[]);

  return (
    <div className="space-y-6">
      {/* Header with real-time status */}
      <div className="flex justify-between items-center">
        <div>
          <h1 className="text-3xl font-bold text-gray-900">Email System Dashboard</h1>
          <div className="flex items-center mt-2 space-x-4">
            <span className={`inline-flex items-center px-2 py-1 rounded-full text-xs ${
              connectionStatus === 'Connected' ? 'bg-green-100 text-green-800' : 'bg-red-100 text-red-800'
            }`}>
              <span className={`w-2 h-2 rounded-full mr-1 ${
                connectionStatus === 'Connected' ? 'bg-green-400' : 'bg-red-400'
              }`}></span>
              Real-time: {connectionStatus}
            </span>
            {realtimeUpdates > 0 && (
              <span className="inline-flex items-center px-2 py-1 rounded-full text-xs bg-blue-100 text-blue-800">
                🔄 {realtimeUpdates} live updates
              </span>
            )}
          </div>
        </div>
        <button
          onClick={handleRefresh}
          className="bg-blue-600 text-white px-4 py-2 rounded-lg hover:bg-blue-700 transition-colors flex items-center gap-2"
        >
          <svg className="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15" />
          </svg>
          Refresh
        </button>
      </div>

      {/* Stats Cards with real-time updates */}
      {emailStats && (
        <div className="grid grid-cols-1 md:grid-cols-4 gap-6">
          <div className="bg-white p-6 rounded-lg shadow relative">
            {realtimeUpdates > 0 && (
              <div className="absolute top-2 right-2 w-3 h-3 bg-green-400 rounded-full animate-pulse"></div>
            )}
            <div className="flex items-center">
              <div className="p-3 rounded-full bg-blue-100">
                <svg className="w-6 h-6 text-blue-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M3 8l7.89 4.26a2 2 0 002.22 0L21 8M5 19h14a2 2 0 002-2V7a2 2 0 00-2-2H5a2 2 0 00-2 2v10a2 2 0 002 2z" />
                </svg>
              </div>
              <div className="ml-4">
                <p className="text-sm font-medium text-gray-600">Total Emails</p>
                <p className="text-2xl font-semibold text-gray-900">{emailStats.totalEmails}</p>
              </div>
            </div>
          </div>

          <div className="bg-white p-6 rounded-lg shadow relative">
            {realtimeUpdates > 0 && (
              <div className="absolute top-2 right-2 w-3 h-3 bg-green-400 rounded-full animate-pulse"></div>
            )}
            <div className="flex items-center">
              <div className="p-3 rounded-full bg-green-100">
                <svg className="w-6 h-6 text-green-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M5 13l4 4L19 7" />
                </svg>
              </div>
              <div className="ml-4">
                <p className="text-sm font-medium text-gray-600">Completed</p>
                <p className="text-2xl font-semibold text-gray-900">{emailStats.completed}</p>
              </div>
            </div>
          </div>

          <div className="bg-white p-6 rounded-lg shadow relative">
            {realtimeUpdates > 0 && (
              <div className="absolute top-2 right-2 w-3 h-3 bg-green-400 rounded-full animate-pulse"></div>
            )}
            <div className="flex items-center">
              <div className="p-3 rounded-full bg-red-100">
                <svg className="w-6 h-6 text-red-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </div>
              <div className="ml-4">
                <p className="text-sm font-medium text-gray-600">Failed</p>
                <p className="text-2xl font-semibold text-gray-900">{emailStats.failed}</p>
              </div>
            </div>
          </div>

          <div className="bg-white p-6 rounded-lg shadow relative">
            {realtimeUpdates > 0 && (
              <div className="absolute top-2 right-2 w-3 h-3 bg-green-400 rounded-full animate-pulse"></div>
            )}
            <div className="flex items-center">
              <div className="p-3 rounded-full bg-yellow-100">
                <svg className="w-6 h-6 text-yellow-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
                </svg>
              </div>
              <div className="ml-4">
                <p className="text-sm font-medium text-gray-600">Success Rate</p>
                <p className="text-2xl font-semibold text-gray-900">{emailStats.successRate.toFixed(1)}%</p>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Charts remain the same */}
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        {/* Status Distribution */}
        <div className="bg-white p-6 rounded-lg shadow">
          <h2 className="text-lg font-semibold text-gray-900 mb-4">Email Status Distribution</h2>
          <ResponsiveContainer width="100%" height={300}>
            <PieChart>
              <Pie
                data={pieData}
                cx="50%"
                cy="50%"
                labelLine={false}
                label={({ name, percent }) => `${name} ${(percent * 100).toFixed(0)}%`}
                outerRadius={80}
                fill="#8884d8"
                dataKey="value"
              >
                {pieData.map((entry, index) => (
                  <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                ))}
              </Pie>
              <Tooltip />
            </PieChart>
          </ResponsiveContainer>
        </div>

        {/* Timeline */}
        <div className="bg-white p-6 rounded-lg shadow">
          <h2 className="text-lg font-semibold text-gray-900 mb-4">Email Activity (Last 24 Hours)</h2>
          <ResponsiveContainer width="100%" height={300}>
            <BarChart data={timelineData}>
              <CartesianGrid strokeDasharray="3 3" />
              <XAxis dataKey="hour" />
              <YAxis />
              <Tooltip />
              <Legend />
              <Bar dataKey="Completed" fill="#10B981" />
              <Bar dataKey="Failed" fill="#EF4444" />
              <Bar dataKey="Processing" fill="#F59E0B" />
            </BarChart>
          </ResponsiveContainer>
        </div>
      </div>
    </div>
  );
};

export default Dashboard;
