// (Update with SignalR integration)
import React, { useState, useEffect } from 'react';
import { useForm } from 'react-hook-form';
import { toast } from 'react-toastify';
import { applicationService } from '../services/api';
import { signalRService, ApplicationEmailNotification } from '../services/signalRService';
import { ApplicationRequest } from '../types';

interface FormData {
  applicantName: string;
  applicantEmail: string;
  applicationType: string;
  phoneNumber: string;
  income: string;
  employmentStatus: string;
}

const ApplicationForm: React.FC = () => {
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [submittedApplication, setSubmittedApplication] = useState<string | null>(null);
  const [emailStatus, setEmailStatus] = useState<string>('');
  const [signalRStatus, setSignalRStatus] = useState<string>('Connecting...');

  const {
    register,
    handleSubmit,
    formState: { errors },
    reset
  } = useForm<FormData>();

  useEffect(() => {
    // Initialize SignalR connection
    const initializeSignalR = async () => {
      try {
        await signalRService.startConnection();
        setSignalRStatus('Connected');
      } catch (error) {
        setSignalRStatus('Failed to connect');
        console.error('Failed to initialize SignalR:', error);
      }
    };

    initializeSignalR();

    // Listen for email status changes
    const handleEmailStatusChange = (event: CustomEvent<ApplicationEmailNotification>) => {
      const notification = event.detail;
      if (notification.applicationId === submittedApplication) {
        setEmailStatus(notification.status);
      }
    };

    window.addEventListener('emailStatusChanged', handleEmailStatusChange as EventListener);

    return () => {
      window.removeEventListener('emailStatusChanged', handleEmailStatusChange as EventListener);
      signalRService.stopConnection();
    };
  }, [submittedApplication]);

  const onSubmit = async (data: FormData) => {
    setIsSubmitting(true);
    
    try {
      const applicationRequest: ApplicationRequest = {
        applicantName: data.applicantName,
        applicantEmail: data.applicantEmail,
        applicationType: data.applicationType,
        additionalData: {
          phoneNumber: data.phoneNumber,
          income: data.income,
          employmentStatus: data.employmentStatus
        }
      };

      const response = await applicationService.submitApplication(applicationRequest);
      
      toast.success('Application submitted successfully!');
      setSubmittedApplication(response.applicationId);
      setEmailStatus('Initiated');
      
      // Join SignalR group for this application
      await signalRService.joinApplicationGroup(response.applicationId);
      
      reset();
    } catch (error: any) {
      toast.error(error.response?.data?.message || 'Failed to submit application');
    } finally {
      setIsSubmitting(false);
    }
  };

  if (submittedApplication) {
    return (
      <div className="max-w-md mx-auto mt-8 p-6 bg-green-50 border border-green-200 rounded-lg">
        <div className="text-center">
          <div className="w-16 h-16 mx-auto mb-4 bg-green-100 rounded-full flex items-center justify-center">
            <svg className="w-8 h-8 text-green-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M5 13l4 4L19 7" />
            </svg>
          </div>
          <h2 className="text-xl font-semibold text-green-800 mb-2">Application Submitted!</h2>
          <p className="text-green-700 mb-4">
            Your application has been successfully submitted and a confirmation email will be sent shortly.
          </p>
          
          {/* Real-time email status */}
          <div className="bg-white p-4 rounded border border-green-200 mb-4">
            <div className="mb-2">
              <p className="text-sm text-gray-600">Application ID:</p>
              <p className="font-mono text-sm text-gray-800 break-all">{submittedApplication}</p>
            </div>
            <div className="mb-2">
              <p className="text-sm text-gray-600">Email Status:</p>
              <span className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${
                emailStatus === 'Completed' ? 'bg-green-100 text-green-800' :
                emailStatus === 'Processing' ? 'bg-yellow-100 text-yellow-800' :
                emailStatus === 'Failed' ? 'bg-red-100 text-red-800' :
                'bg-blue-100 text-blue-800'
              }`}>
                {emailStatus || 'Initiated'}
              </span>
            </div>
          </div>

          {/* SignalR connection status */}
          <div className="mb-4">
            <p className="text-xs text-gray-500">
              Real-time updates: <span className={signalRStatus === 'Connected' ? 'text-green-600' : 'text-red-600'}>
                {signalRStatus}
              </span>
            </p>
          </div>
          
          <button
            onClick={async () => {
              if (submittedApplication) {
                await signalRService.leaveApplicationGroup(submittedApplication);
              }
              setSubmittedApplication(null);
              setEmailStatus('');
              reset();
            }}
            className="bg-green-600 text-white px-4 py-2 rounded hover:bg-green-700 transition-colors"
          >
            Submit Another Application
          </button>
        </div>
      </div>
    );
  }

  return (
    <div className="max-w-md mx-auto mt-8 p-6 bg-white shadow-lg rounded-lg">
      <h2 className="text-2xl font-bold text-gray-800 mb-6 text-center">Submit Application</h2>
      
      {/* SignalR Status Indicator */}
      <div className="mb-4 text-center">
        <span className={`inline-flex items-center px-2 py-1 rounded-full text-xs ${
          signalRStatus === 'Connected' ? 'bg-green-100 text-green-800' : 'bg-red-100 text-red-800'
        }`}>
          <span className={`w-2 h-2 rounded-full mr-1 ${
            signalRStatus === 'Connected' ? 'bg-green-400' : 'bg-red-400'
          }`}></span>
          Real-time notifications: {signalRStatus}
        </span>
      </div>
      
      <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
        {/* Existing form fields remain the same */}
        <div>
          <label className="block text-sm font-medium text-gray-700 mb-1">
            Full Name *
          </label>
          <input
            {...register('applicantName', { 
              required: 'Full name is required',
              minLength: { value: 2, message: 'Name must be at least 2 characters' }
            })}
            className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500"
            placeholder="Enter your full name"
          />
          {errors.applicantName && (
            <p className="text-red-500 text-xs mt-1">{errors.applicantName.message}</p>
          )}
        </div>

        <div>
          <label className="block text-sm font-medium text-gray-700 mb-1">
            Email Address *
          </label>
          <input
            type="email"
            {...register('applicantEmail', { 
              required: 'Email is required',
              pattern: {
                value: /^[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}$/i,
                message: 'Invalid email address'
              }
            })}
            className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500"
            placeholder="Enter your email address"
          />
          {errors.applicantEmail && (
            <p className="text-red-500 text-xs mt-1">{errors.applicantEmail.message}</p>
          )}
        </div>

        <div>
          <label className="block text-sm font-medium text-gray-700 mb-1">
            Application Type *
          </label>
          <select
            {...register('applicationType', { required: 'Application type is required' })}
            className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500"
          >
            <option value="">Select application type</option>
            <option value="Loan">Personal Loan</option>
            <option value="Account">Bank Account</option>
            <option value="Card">Credit Card</option>
            <option value="Mortgage">Mortgage</option>
          </select>
          {errors.applicationType && (
            <p className="text-red-500 text-xs mt-1">{errors.applicationType.message}</p>
          )}
        </div>

        <div>
          <label className="block text-sm font-medium text-gray-700 mb-1">
            Phone Number
          </label>
          <input
            type="tel"
            {...register('phoneNumber')}
            className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500"
            placeholder="Enter your phone number"
          />
        </div>

        <div>
          <label className="block text-sm font-medium text-gray-700 mb-1">
            Annual Income
          </label>
          <input
            type="number"
            {...register('income')}
            className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500"
            placeholder="Enter your annual income"
          />
        </div>

        <div>
          <label className="block text-sm font-medium text-gray-700 mb-1">
            Employment Status
          </label>
          <select
            {...register('employmentStatus')}
            className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500"
          >
            <option value="">Select employment status</option>
            <option value="Employed">Employed</option>
            <option value="Self-Employed">Self-Employed</option>
            <option value="Unemployed">Unemployed</option>
            <option value="Retired">Retired</option>
            <option value="Student">Student</option>
          </select>
        </div>

        <button
          type="submit"
          disabled={isSubmitting}
          className="w-full bg-blue-600 text-white py-2 px-4 rounded-md hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-500 disabled:bg-gray-400 disabled:cursor-not-allowed transition-colors"
        >
          {isSubmitting ? 'Submitting...' : 'Submit Application'}
        </button>
      </form>
    </div>
  );
};

export default ApplicationForm;
