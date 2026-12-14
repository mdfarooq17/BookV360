pipeline {
    agent any

    options {
        skipDefaultCheckout()
        disableConcurrentBuilds()
        timestamps()
    }

    environment {
        IMAGE_NAME = 'bookv360'
        GIT_TERMINAL_PROMPT = '0'
    }

    stages {

        stage('Checkout Source Code') {
            steps {
                git branch: 'master',
                    url: 'https://github.com/mdfarooq17/BookV360.git'
            }
        }

        stage('Verify Environment') {
            steps {
                bat 'docker version'
                bat 'kubectl version --client'
            }
        }

        stage('Restore, Build and Publish') {
            steps {
                bat 'docker build -t %IMAGE_NAME%:%BUILD_NUMBER% .'
            }
        }

        stage('Verify Docker Image') {
            steps {
                bat 'docker image inspect %IMAGE_NAME%:%BUILD_NUMBER% --format "{{.Id}}"'
            }
        }

        stage('Deploy to Kubernetes') {
            steps {
                withCredentials([
                    file(
                        credentialsId: 'bookv360-kubeconfig',
                        variable: 'KUBECONFIG'
                    )
                ]) {
                    bat 'kubectl apply -f kubernetes/service.yaml'

                    bat 'kubectl set image -f kubernetes/deployment.yaml bookv360=%IMAGE_NAME%:%BUILD_NUMBER% --local -o yaml | kubectl apply -f -'
                }
            }
        }

        stage('Verify Deployment') {
            steps {
                withCredentials([
                    file(
                        credentialsId: 'bookv360-kubeconfig',
                        variable: 'KUBECONFIG'
                    )
                ]) {
                    bat 'kubectl rollout status deployment/bookv360 --timeout=360s'
                    bat 'kubectl get deployments'
                    bat 'kubectl get pods -l app=bookv360'
                    bat 'kubectl get services'
                }
            }
        }
    }

    post {
        success {
            echo 'BookV360 CI/CD deployment successful!'
        }

        failure {
            echo 'Deployment failed. Check Console Output.'
        }

        always {
            echo 'Pipeline execution completed.'
        }
    }
}
